using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public sealed record ReserveRequest(Guid OperacionId, Guid CommandId, string ExpectedVersion, decimal? PrecioEsperado = null, string? MonedaEsperada = null);
public sealed record ReservationRequest(Guid OperacionId, Guid CommandId, long FencingToken, string? PriceVersion = null);
public sealed record ReservationState(Guid ReservaId, Guid OperacionId, int PropiedadId, long FencingToken,
    string EstadoReserva, string EstadoPropiedad, DateTime ExpiresAtUtc, string Version, decimal PrecioVenta,
    string Moneda, string PriceVersion, bool Replay = false, object? ResultadoComando = null) {
    public string PrecioVentaExacta=>PrecioVenta.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
}

public sealed class ReservationService(ContextDatabase db, TimeProvider clock, IConfiguration config)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private static string Issuer(ClaimsPrincipal user) => user.FindFirstValue("iss") ?? throw new CatalogException("Identidad requerida.", 401);
    private static string Subject(ClaimsPrincipal user) => user.FindFirstValue("sub") ?? throw new CatalogException("Identidad requerida.", 401);
    private static string Owner(ClaimsPrincipal user) => CatalogProtocol.Hash("comercial|" + Issuer(user) + "|" + Subject(user));
    private static void Own(CatalogReservation r, ClaimsPrincipal user)
    {
        if (r.Origin != "comercial" || r.ActorIssuer != Issuer(user) || r.ActorSubject != Subject(user))
            throw new CatalogException("No puedes operar sobre esta reserva.", 403, "RESERVA_AJENA");
    }
    private static ReservationState Reply(CatalogReservation r, Propiedad p, bool replay = false) =>
        new(r.Id, r.OperationId, r.PropiedadId, r.FencingToken, r.Estado, p.Estado, DateTime.SpecifyKind(r.ExpiresAt, DateTimeKind.Utc),
            CatalogProtocol.Version(p.Version), r.PrecioVenta, r.Moneda, r.PriceVersion, replay);

    public async Task<ReservationState> Reserve(int id, ReserveRequest request, ClaimsPrincipal actor, CancellationToken ct)
    {
        CatalogException.Require(request.OperacionId != Guid.Empty && request.CommandId != Guid.Empty, "operacion_id", "Usa UUID válidos.");
        var owner = Owner(actor);
        var hash = CatalogProtocol.Hash("reserve|" + id + "|" + CatalogProtocol.Canonical(JsonSerializer.SerializeToElement(request)));
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.LockCatalog(ct);
        var old = await db.CatalogCommands.FindAsync([CatalogProtocol.Key(owner, request.CommandId)], ct);
        if (old is not null)
        {
            if (old.RequestHash != hash) throw new CatalogException("La clave identifica otros datos.", 409, "IDEMPOTENCY_KEY_REUSED");
            var existing = await db.CatalogReservations.SingleAsync(x => x.Origin == "comercial" && x.OperationId == request.OperacionId, ct);
            Own(existing, actor);
            var parent = (await db.LockProperty(existing.PropiedadId, ct))!;
            await ExpireLocked(existing, parent, ct);
            await tx.CommitAsync(ct); return Reply(existing, parent, true) with { ResultadoComando=JsonSerializer.Deserialize<ReservationState>(old.Result) };
        }
        if (await db.CatalogReservations.AnyAsync(x => x.Origin == "comercial" && x.OperationId == request.OperacionId, ct))
            throw new CatalogException("La operación ya tiene una reserva; consulta su estado.", 409, "OPERACION_INCOMPATIBLE");
        var property = await db.LockProperty(id, ct) ?? throw new CatalogException("Propiedad inexistente.", 404);
        if (await db.CatalogReservations.SingleOrDefaultAsync(x => x.PropiedadId == id && x.Vigente, ct) is { } current)
            await ExpireLocked(current, property, ct);
        if (!property.Activo || property.Estado != "Disponible" || await db.CatalogReservations.AnyAsync(x => x.PropiedadId == id && x.Vigente, ct))
            throw new CatalogException("La propiedad no está disponible.", 409, "RESERVA_EN_CONFLICTO");
        if (request.ExpectedVersion != CatalogProtocol.Version(property.Version)) { await tx.CommitAsync(ct); throw new CatalogException("La oferta cambió.", 412, "VERSION_CONFLICT"); }
        if (request.PrecioEsperado is decimal expected && expected != property.PrecioVenta || request.MonedaEsperada is not null && request.MonedaEsperada != property.Moneda)
            throw new CatalogException("El precio o moneda cambiaron.", 409, "PRECIO_CAMBIO");
        var reservation = new CatalogReservation { PropiedadId = id, OperationId = request.OperacionId,
            ActorIssuer = Issuer(actor), ActorSubject = Subject(actor), FencingToken = checked(++property.UltimoFence),
            ExpiresAt = Now.AddMinutes(Math.Clamp(config.GetValue<int>("Reservations:TtlMinutes", 15), 1, 60)),
            PrecioVenta = property.PrecioVenta, Moneda = property.Moneda, PriceVersion = CatalogProtocol.Version(property.Version),
            CreatedAt = Now, UpdatedAt = Now };
        db.CatalogReservations.Add(reservation);
        property.Estado = "Reservado"; property.UpdatedAt = Now;
        await db.SaveChangesAsync(ct);
        var result = Reply(reservation, property);
        await Receipt(owner, request.CommandId, hash, result, ct);
        await tx.CommitAsync(ct); return result;
    }
    public async Task<ReservationState> Change(Guid id, string action, ReservationRequest request, ClaimsPrincipal actor, CancellationToken ct)
    {
        CatalogException.Require(request.CommandId != Guid.Empty && request.OperacionId != Guid.Empty, "command_id", "Usa UUID válidos.");
        var owner = Owner(actor);
        var hash = CatalogProtocol.Hash(action + "|" + id + "|" + CatalogProtocol.Canonical(JsonSerializer.SerializeToElement(request)));
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.LockCatalog(ct);
        var reservation = await db.CatalogReservations.FindAsync([id], ct) ?? throw new CatalogException("Reserva inexistente.", 404);
        Own(reservation, actor);
        if (reservation.OperationId != request.OperacionId || reservation.FencingToken != request.FencingToken)
            throw new CatalogException("La operación o generación no corresponde.", 409, "OPERACION_INCOMPATIBLE");
        var property = (await db.LockProperty(reservation.PropiedadId, ct))!;
        var prior = await db.CatalogCommands.FindAsync([CatalogProtocol.Key(owner, request.CommandId)], ct);
        await ExpireLocked(reservation, property, ct);
        if (prior is not null)
        {
            if (prior.RequestHash != hash) throw new CatalogException("La clave identifica otros datos.", 409, "IDEMPOTENCY_KEY_REUSED");
            await tx.CommitAsync(ct); return Reply(reservation, property, true) with { ResultadoComando=JsonSerializer.Deserialize<ReservationState>(prior.Result) };
        }
        if (!reservation.Vigente || reservation.Estado != "Retenida" || reservation.ExpiresAt <= Now || property.UltimoFence != reservation.FencingToken || property.Estado != "Reservado")
        {
            // Persist a natural expiration even when this command is rejected.
            await tx.CommitAsync(ct);
            throw new CatalogException("La reserva ya no permite esta transición.", 409, "RESERVA_NO_VIGENTE");
        }
        if (action == "confirmar")
        {
            if (request.PriceVersion != reservation.PriceVersion || property.PrecioVenta != reservation.PrecioVenta || property.Moneda != reservation.Moneda)
                throw new CatalogException("La oferta no coincide con la reserva.", 409, "PRECIO_CAMBIO");
            reservation.Estado = "Confirmada"; property.Estado = "Vendido";
        }
        else if (action == "liberar") { reservation.Estado = "Liberada"; reservation.Vigente = false; property.Estado = "Disponible"; }
        else if (action == "renovar") reservation.ExpiresAt = Now.AddMinutes(Math.Clamp(config.GetValue<int>("Reservations:TtlMinutes", 15), 1, 60));
        else throw new CatalogException("Comando desconocido.", 404);
        reservation.UpdatedAt = Now; property.UpdatedAt = Now;
        await db.SaveChangesAsync(ct);
        var result = Reply(reservation, property);
        await Receipt(owner, request.CommandId, hash, result, ct);
        await tx.CommitAsync(ct); return result;
    }
    public async Task<ReservationState> Get(Guid operation, ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct); await db.LockCatalog(ct);
        var row = await db.CatalogReservations.SingleOrDefaultAsync(x => x.Origin == "comercial" && x.OperationId == operation, ct)
            ?? throw new CatalogException("Reserva no encontrada.", 404);
        Own(row, actor);
        var property = (await db.LockProperty(row.PropiedadId, ct))!;
        await ExpireLocked(row, property, ct); await tx.CommitAsync(ct); return Reply(row, property);
    }
    public async Task<object> Command(Guid command, ClaimsPrincipal actor, CancellationToken ct)
    {
        var receipt = await Receipt(command, actor, ct);
        return new { resultado_comando = receipt, estado_actual = await Get(receipt.OperacionId, actor, ct) };
    }
    public async Task<ReservationState> Receipt(Guid command, ClaimsPrincipal actor, CancellationToken ct)
    {
        var record = await db.CatalogCommands.FindAsync([CatalogProtocol.Key(Owner(actor), command)], ct)
            ?? throw new CatalogException("Comando no encontrado.", 404);
        return JsonSerializer.Deserialize<ReservationState>(record.Result)!;
    }
    public async Task<int> Expire(CancellationToken ct)
    {
        var ids = await db.CatalogReservations.AsNoTracking().Where(x => x.Vigente && x.Estado == "Retenida" && x.ExpiresAt <= Now).OrderBy(x => x.ExpiresAt).Select(x => x.Id).Take(100).ToListAsync(ct);
        foreach (var id in ids)
        {
            db.ChangeTracker.Clear(); await using var tx = await db.Database.BeginTransactionAsync(ct); await db.LockCatalog(ct);
            var row = (await db.CatalogReservations.FindAsync([id], ct))!;
            var property = (await db.LockProperty(row.PropiedadId, ct))!;
            await ExpireLocked(row, property, ct); await tx.CommitAsync(ct);
        }
        return ids.Count;
    }
    private async Task ExpireLocked(CatalogReservation row, Propiedad property, CancellationToken ct)
    {
        if (!row.Vigente || row.Estado != "Retenida" || row.ExpiresAt > Now) return;
        if (property.UltimoFence != row.FencingToken || property.Estado != "Reservado")
            throw new CatalogException("Disponibilidad inconsistente; requiere revisión.", 409, "AVAILABILITY_INCONSISTENT");
        row.Vigente = false; row.Estado = "Vencida"; row.UpdatedAt = Now;
        property.Estado = "Disponible"; property.UpdatedAt = Now; await db.SaveChangesAsync(ct);
    }
    private async Task Receipt(string owner, Guid command, string hash, ReservationState result, CancellationToken ct)
    {
        db.CatalogCommands.Add(new CatalogCommand { Key = CatalogProtocol.Key(owner, command), Owner = owner, CommandId = command,
            RequestHash = hash, Result = JsonSerializer.Serialize(result), Status = 200, CreatedAt = Now, RequiredPermission = "acceso_ventas" });
        await db.SaveChangesAsync(ct);
    }
}
