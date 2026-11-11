using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;

namespace MSMultilider.Propiedades.Controllers;

[ApiController, Authorize, Route("api/catalogo")]
public sealed class AggregateCatalogController(ContextDatabase db) : ControllerBase
{
    [HttpGet("inventario"), Authorize(Policy = "acceso_propiedades")]
    public async Task<IActionResult> Inventory(string? tipo, string? estado, string? moneda,
        [FromQuery(Name = "ciudad_id")] int? ciudad, [FromQuery(Name = "distrito_id")] int? distrito,
        [FromQuery(Name = "sector_urbano_id")] int? sector,
        [FromQuery(Name = "precio_min")] decimal? min, [FromQuery(Name = "precio_max")] decimal? max,
        int page = 1, [FromQuery(Name = "per_page")] int size = 100, CancellationToken ct = default)
    {
        var properties = db.Propiedades.AsNoTracking().Where(x => x.Activo);
        if (!string.IsNullOrEmpty(tipo) && tipo != "Todos") properties = properties.Where(x => x.Tipo == tipo);
        if (!string.IsNullOrEmpty(estado) && estado != "Todos") properties = properties.Where(x => x.Estado == estado);
        if (!string.IsNullOrEmpty(moneda) && moneda != "Todos") properties = properties.Where(x => x.Moneda == moneda);
        if (ciudad.HasValue) properties = properties.Where(x => x.SectorUrbano.Distrito.CiudadId == ciudad);
        if (distrito.HasValue) properties = properties.Where(x => x.SectorUrbano.DistritoId == distrito);
        if (sector.HasValue) properties = properties.Where(x => x.SectorUrbanoId == sector);
        if (min.HasValue) properties = properties.Where(x => x.PrecioVenta >= min);
        if (max.HasValue) properties = properties.Where(x => x.PrecioVenta <= max);
        var query = properties.OrderBy(x => x.Id).Select(x => new {
            x.Id, x.Codigo, x.Tipo, x.Estado, x.PrecioVenta, x.Moneda, x.Activo, x.SuperficieM2,
            x.SuperficieConstruidaM2, x.Habitaciones, x.Banos, x.Direccion, x.NroLote, x.FrenteMts, x.FondoMts, x.EsEsquina,
            sector_urbano = x.SectorUrbano.Nombre, distrito = x.SectorUrbano.Distrito.Nombre,
            ciudad = x.SectorUrbano.Distrito.Ciudad.Nombre
        });
        return Ok(await Page(query, page, size, ct));
    }

    [HttpGet("propiedades-ciudad")]
    public async Task<IActionResult> City([FromQuery(Name = "ciudad_id")] int city, int page = 1,
        [FromQuery(Name = "per_page")] int size = 100, CancellationToken ct = default)
    {
        if (!User.HasClaim("permission", "acceso_correo_masivo")) return Forbid();
        if (!await db.Ciudades.AnyAsync(x => x.Id == city && x.Estado, ct)) throw new CatalogException("Ciudad inválida.", 422);
        var query = db.Propiedades.AsNoTracking().Where(x => x.SectorUrbano.Distrito.CiudadId == city)
            .OrderBy(x => x.Id).Select(x => new { x.Id });
        return Ok(await Page(query, page, size, ct));
    }

    private static async Task<object> Page<T>(IQueryable<T> query, int page, int size, CancellationToken ct)
    {
        page = Math.Clamp(page, 1, 1000000);
        size = Math.Clamp(size, 1, 100);
        var total = await query.CountAsync(ct);
        var data = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new { data, total, current_page = page, per_page = size, last_page = Math.Max(1, (int)Math.Ceiling((double)total / size)) };
    }
}
