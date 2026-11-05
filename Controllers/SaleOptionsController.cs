using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;
namespace MSMultilider.Propiedades.Controllers;
[ApiController,Route("api/catalogo/opciones-venta"),Authorize(Policy="acceso_ventas")]
public sealed class SaleOptionsController(ContextDatabase db):ControllerBase {
    [HttpGet]public async Task<IActionResult> Get(string? search,CancellationToken ct) {
        var query=db.Propiedades.AsNoTracking().Where(x=>x.Activo&&x.Estado=="Disponible");
        if(!string.IsNullOrWhiteSpace(search))query=query.Where(x=>x.Codigo!=null&&x.Codigo.Contains(search));
        var rows=await query.OrderBy(x=>x.Id).Take(100).Select(x=>new{x.Id,x.Codigo,x.Tipo,x.PrecioVenta,x.Moneda,x.SuperficieM2,x.Estado,x.Activo,x.Version}).ToListAsync(ct);
        return Ok(rows.Select(x=>new{x.Id,x.Codigo,x.Tipo,x.PrecioVenta,x.Moneda,x.SuperficieM2,x.Estado,x.Activo,version=CatalogProtocol.Version(x.Version)}));
    }
}
