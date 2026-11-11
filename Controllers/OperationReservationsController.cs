using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Multilider.Operations;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Models;
using MSMultilider.Propiedades.Services;
namespace MSMultilider.Propiedades.Controllers;
public sealed record ReverseReservation(Guid CommandId,long FencingToken);
[ApiController,Route("internal/catalogo/v2/operaciones"),AllowAnonymous]
public sealed class OperationReservationsController(ContextDatabase db,ReservationService reservations,OperationChannel channel,IConfiguration config):ControllerBase {
    [HttpGet("{op:guid}/recibos/{step}")]
    public async Task<IActionResult> Receipt(Guid op,string step,CancellationToken ct) {
        var grant=await channel.Authorize(HttpContext,op,"read",config);
        var command=OperationProtocol.Command(op,step);
        if(step=="revertir" && grant.Kind=="anulacion" && grant.ParentOperationId.HasValue) {
            var owner=CatalogProtocol.Hash("anulacion|"+grant.ActorIssuer+"|"+grant.ActorSubject);
            var row=await db.CatalogCommands.FindAsync([CatalogProtocol.Key(owner,command)],ct)
                ??throw new CatalogException("Comando no encontrado.",404);
            return Content(row.Result,"application/json");
        }
        if(grant.Kind!="venta" || step is not ("reservar" or "confirmar" or "liberar" or "renovar:PrepararFinanzas" or "renovar:AutorizarConfirmacion"))
            throw new CatalogException("Paso incompatible.",409);
        var receipt=await reservations.Receipt(command,OperationProtocol.Principal(grant),ct);
        if(receipt.OperacionId!=op || receipt.PropiedadId!=grant.ResourceId)throw new CatalogException("Recibo incompatible.",409);
        return Ok(receipt);
    }
    [HttpGet("{op:guid}/oferta")]
    public async Task<IActionResult> Offer(Guid op,CancellationToken ct) {
        var grant=await channel.Authorize(HttpContext,op,"read",config);
        var p=await db.Propiedades.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==grant.ResourceId,ct)??throw new CatalogException("Propiedad no encontrada.",404);
        return Ok(new{p.Id,p.Codigo,p.PrecioVenta,p.Moneda,p.Estado,p.Activo,version=CatalogProtocol.Version(p.Version)});
    }
    [HttpGet("{op:guid}/reserva")]
    public async Task<IActionResult> Get(Guid op,CancellationToken ct) {
        var caller=await OperationProtocol.Caller(HttpContext,config);
        if(caller is not ("comercial" or "finanzas"))throw new ProtocolException("Servicio no autorizado.",403);
        var grant=await channel.Check(op,"read",ct);
        return Ok(await reservations.Get(grant.ParentOperationId??op,OperationProtocol.Principal(grant),ct));
    }
    [HttpGet("{op:guid}/documento")]
    public async Task<IActionResult> Document(Guid op,CancellationToken ct) {
        var grant=await channel.Authorize(HttpContext,op,"read",config);
        var p=await db.Propiedades.AsNoTracking().Include(p=>p.Propietarios).Include(p=>p.SectorUrbano).ThenInclude(s=>s.Distrito).ThenInclude(d=>d.Ciudad)
            .SingleOrDefaultAsync(p=>p.Id==grant.ResourceId,ct)??throw new CatalogException("Propiedad no encontrada.",404);
        var s=p.SectorUrbano;var d=s.Distrito;var c=d.Ciudad;
        return Ok(new{p.Id,p.Codigo,p.Tipo,p.PrecioVenta,p.Moneda,p.SuperficieM2,p.SuperficieConstruidaM2,p.FrenteMts,p.FondoMts,
            p.Direccion,p.NroLote,p.ColindaNorte,p.ColindaSur,p.ColindaEste,p.ColindaOeste,
            propietarios=p.Propietarios.Select(o=>new{o.Id,o.Tipo,o.Ci,o.LugarExpedicion,o.NombreCompleto,o.NombreEmpresa,o.Nit,o.Direccion,o.Telefono,o.Correo}),
            sector_urbano=new{s.Id,s.Nombre,s.Uv,s.Manzano,distrito=new{d.Id,d.Nombre,ciudad=new{c.Id,c.Nombre,c.Departamento}}}});
    }
    [HttpPost("{op:guid}/reservar")]
    public async Task<IActionResult> Reserve(Guid op,ReserveRequest request,CancellationToken ct) {
        var grant=await channel.Authorize(HttpContext,op,"reserve",config);
        if(request.OperacionId!=op)throw new CatalogException("Operación incompatible.",409);
        return Ok(await reservations.Reserve(grant.ResourceId,request,OperationProtocol.Principal(grant),ct));
    }
    [HttpPost("{op:guid}/{transition:regex(^(confirmar|renovar|liberar)$)}")]
    public async Task<IActionResult> Change(Guid op,string transition,ReservationRequest request,CancellationToken ct) {
        var action=transition;
        var scope=action switch{"confirmar"=>"confirm","renovar"=>"renew",_=>"release"};
        var grant=await channel.Authorize(HttpContext,op,scope,config);
        if(request.OperacionId!=op)throw new CatalogException("Operación incompatible.",409);
        var row=await db.CatalogReservations.AsNoTracking().SingleOrDefaultAsync(x=>x.OperationId==op&&x.Origin=="comercial",ct)??throw new CatalogException("Reserva no encontrada.",404);
        return Ok(await reservations.Change(row.Id,action,request,OperationProtocol.Principal(grant),ct));
    }
    [HttpPost("{op:guid}/revertir-confirmacion")]
    public async Task<IActionResult> Reverse(Guid op,ReverseReservation request,CancellationToken ct) {
        var grant=await channel.Authorize(HttpContext,op,"reverse",config);
        if(grant.Kind!="anulacion"||grant.ParentOperationId is null||request.CommandId==Guid.Empty)throw new CatalogException("Anulación incompatible.",409);
        // Financial closure is queried from its authority, outside the catalog transaction.
        var closure=await channel.Send("finanzas",HttpMethod.Get,$"internal/finanzas/v1/operaciones/{op:D}/closure",null,ct);
        if(closure.GetProperty("estado").GetString()!="Cerrada" || closure.GetProperty("operacion_id").GetGuid()!=op ||
            closure.GetProperty("venta_operacion_id").GetGuid()!=grant.ParentOperationId ||
            closure.GetProperty("propiedad_id").GetInt32()!=grant.ResourceId)throw new CatalogException("Falta cierre financiero verificable.",409);
        await using var tx=await db.Database.BeginTransactionAsync(ct);await db.LockCatalog(ct);
        var reservation=await db.CatalogReservations.SingleOrDefaultAsync(x=>x.OperationId==grant.ParentOperationId&&x.Origin=="comercial",ct)
            ??throw new CatalogException("Reserva no encontrada.",404);
        var property=(await db.LockProperty(reservation.PropiedadId,ct))!;
        var owner=CatalogProtocol.Hash("anulacion|"+grant.ActorIssuer+"|"+grant.ActorSubject);
        var key=CatalogProtocol.Key(owner,request.CommandId);
        var hash=OperationProtocol.Hash(new{op,request});
        if(await db.CatalogCommands.FindAsync([key],ct) is {} receipt) {
            if(receipt.RequestHash!=hash)throw new CatalogException("UUID usado con otros datos.",409);
            await tx.CommitAsync(ct);return Content(receipt.Result,"application/json");
        }
        if(reservation.PropiedadId!=grant.ResourceId || reservation.FencingToken!=request.FencingToken ||
            property.UltimoFence!=reservation.FencingToken || reservation.Estado!="Confirmada" || !reservation.Vigente || property.Estado!="Vendido")
            throw new CatalogException("La generación de venta no coincide.",409);
        reservation.Estado="Liberada";reservation.Vigente=false;reservation.UpdatedAt=DateTime.UtcNow;
        property.Estado="Disponible";property.UpdatedAt=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        var result=new{operacion_id=op,venta_operacion_id=reservation.OperationId,reserva_id=reservation.Id,
            propiedad_id=property.Id,fencing_token=reservation.FencingToken,estado_reserva="Liberada",estado_propiedad=property.Estado};
        var json=JsonSerializer.Serialize(result,OperationProtocol.Json);
        db.CatalogCommands.Add(new CatalogCommand{Key=key,Owner=owner,CommandId=request.CommandId,RequestHash=hash,
            Result=json,RequiredPermission="acceso_ventas",Status=200});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Content(json,"application/json");
    }
}
