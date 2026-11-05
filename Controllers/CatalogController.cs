using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[ApiController, Route("api/catalogo"), Authorize(Policy = "acceso_propiedades")]
public sealed class CatalogController(ContextDatabase db, CatalogMedia media) : ControllerBase
{
    [HttpGet("opciones-propiedad")]
    [HttpHead("opciones-propiedad")]
    public async Task<IActionResult> Options(string kind, int page = 1, [FromQuery(Name = "per_page")] int perPage = 1000)
    {
        object result = kind switch
        {
            "propietarios" => await Page(db.Propietarios.Where(x => x.Estado).OrderBy(x => x.NombreCompleto).Select(x => new { x.Id, x.Tipo, x.NombreCompleto, x.NombreEmpresa, x.Estado }), page, perPage),
            "distritos" => await Page(db.Distritos.Where(x => x.Estado).OrderBy(x => x.Nombre).Select(x => new { x.Id, x.Nombre, x.CiudadId, x.Estado, ciudad = new { x.Ciudad.Id, x.Ciudad.Nombre } }), page, perPage),
            "ciudades" => await Page(db.Ciudades.Where(x => x.Estado).OrderBy(x => x.Nombre).Select(x => new { x.Id, x.Nombre, x.Departamento, x.Estado }), page, perPage),
            "sectores" => await Page(db.SectoresUrbanos.Where(x => x.Estado).OrderBy(x => x.Nombre).Select(x => new { x.Id, x.Nombre, x.DistritoId, x.Tipo, x.Uv, x.Manzano, x.Estado }), page, perPage),
            "caracteristicas" => await Page(db.Caracteristicas.Where(x => x.Estado).OrderBy(x => x.Nombre).Select(x => new { x.Id, x.Nombre, x.Tipo, x.Estado }), page, perPage),
            _ => throw new CatalogException("Selector desconocido.")
        };
        return Ok(new { opciones = result, capabilities = new { can_edit_estado = false, reservation_protocol = "catalogo-v1" } });
    }
    private static async Task<PagedResult<object>> Page<T>(IQueryable<T> query, int page, int size)
    {
        var total = await query.CountAsync(); var rows = await query.Skip((page - 1) * size).Take(size).ToListAsync();
        return new() { Data = rows.Cast<object>().ToList(), Total = total, CurrentPage = page, PerPage = size, LastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size)) };
    }
    [HttpGet("imagenes/{id:int}/contenido")]
    [HttpHead("imagenes/{id:int}/contenido")]
    public async Task<IActionResult> Image(int id)
    {
        var row = await db.ImagenesPropiedades.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (row?.StorageKey is null) return NotFound();
        Response.Headers.CacheControl = "private, no-store"; Response.Headers["X-Content-Type-Options"] = "nosniff";
        var path = media.PathFor(row.StorageKey);
        return System.IO.File.Exists(path) ? PhysicalFile(path, row.ContentType ?? "application/octet-stream") : NotFound();
    }
}
