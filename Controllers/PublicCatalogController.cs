using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Models;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[ApiController, Route("api/public/catalogo"), AllowAnonymous]
public sealed class PublicCatalogController(ContextDatabase db, PropiedadService properties, CatalogMedia media) : ControllerBase
{
    private static readonly string[] Fields = ["decimal_values", "id", "codigo", "tipo", "precio_venta", "moneda", "superficie_m2", "superficie_construida_m2", "frente_mts", "fondo_mts", "habitaciones", "banos", "es_esquina", "direccion", "nro_lote", "colinda_norte", "colinda_sur", "colinda_este", "colinda_oeste", "estado", "activo", "es_destacado", "sector_urbano_id", "ubicacion_id", "sector_urbano", "ubicacion", "caracteristicas", "imagenes"];
    private static object Public(Propiedad property)
    {
        var data = JsonSerializer.SerializeToNode(PropiedadService.Map(property), new JsonSerializerOptions(JsonSerializerDefaults.Web) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!.AsObject();
        foreach (var key in data.Select(x => x.Key).Except(Fields).ToArray()) data.Remove(key);
        data["imagenes"] = JsonSerializer.SerializeToNode(property.Imagenes.Where(x => x.Publicada && x.ContentHash is not null)
            .Select(x => new { id = x.Id, propiedad_id = x.PropiedadId, url = CatalogMedia.Metadata(x, true).Url, es_principal = x.EsPrincipal }));
        return data;
    }
    [HttpGet("propiedades")]
    [HttpHead("propiedades")]
    public async Task<IActionResult> Properties(string? tipo, string? search, [FromQuery(Name="ciudad_id")]int? city,
        [FromQuery(Name="distrito_id")]int? district, [FromQuery(Name="sector_urbano_id")]int? sector,
        [FromQuery(Name="precio_min")]decimal? min, [FromQuery(Name="precio_max")]decimal? max, int? habitaciones,
        int page=1,[FromQuery(Name="per_page")]int perPage=12,bool destacados=false)
    {
        var query=properties.Query().AsNoTracking().Where(x=>x.Activo && x.Estado!="Vendido");
        if(destacados)query=query.Where(x=>x.EsDestacado);
        if(!string.IsNullOrEmpty(tipo) && tipo!="Todos")query=query.Where(x=>x.Tipo==tipo);
        if(city.HasValue)query=query.Where(x=>x.SectorUrbano.Distrito.CiudadId==city);
        if(district.HasValue)query=query.Where(x=>x.SectorUrbano.DistritoId==district);
        if(sector.HasValue)query=query.Where(x=>x.SectorUrbanoId==sector);
        if(min.HasValue)query=query.Where(x=>x.PrecioVenta>=min);
        if(max.HasValue)query=query.Where(x=>x.PrecioVenta<=max);
        if(habitaciones.HasValue)query=query.Where(x=>x.Habitaciones>=habitaciones);
        if(!string.IsNullOrWhiteSpace(search))query=query.Where(x=>x.Codigo!=null && x.Codigo.Contains(search) || x.SectorUrbano.Nombre.Contains(search));
        var total=await query.CountAsync();var rows=await query.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Skip((page-1)*perPage).Take(perPage).ToListAsync();
        return Ok(new PagedResult<object>{Data=rows.Select(Public).ToList(),Total=total,CurrentPage=page,PerPage=perPage,LastPage=Math.Max(1,(int)Math.Ceiling(total/(double)perPage))});
    }
    [HttpGet("propiedades/{id:int}")]
    [HttpHead("propiedades/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var row=await properties.Query().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && x.Activo);
        return row is null?NotFound():Ok(Public(row));
    }
    [HttpGet("propiedades/{id:int}/similares")]
    [HttpHead("propiedades/{id:int}/similares")]
    public async Task<IActionResult> Similar(int id)
    {
        var original=await db.Propiedades.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && x.Activo);if(original is null)return NotFound();
        var rows=await properties.Query().AsNoTracking().Where(x=>x.Id!=id && x.Activo && x.Estado!="Vendido" && x.Tipo==original.Tipo).OrderByDescending(x=>x.EsDestacado).ThenBy(x=>x.Id).Take(4).ToListAsync();
        return Ok(rows.Select(Public));
    }
    [HttpGet("ciudades")]
    [HttpHead("ciudades")]
    public async Task<IActionResult> Cities()=>Ok(await db.Ciudades.AsNoTracking().Where(x=>x.Estado).Select(x=>new{x.Id,x.Nombre,x.Departamento,x.Estado}).ToListAsync());
    [HttpGet("distritos")]
    [HttpHead("distritos")]
    public async Task<IActionResult> Districts([FromQuery(Name="ciudad_id")]int? city)=>Ok(await db.Distritos.AsNoTracking().Where(x=>x.Estado && (!city.HasValue || x.CiudadId==city)).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Nombre,x.CiudadId,x.Estado,ciudad=new{x.Ciudad.Id,x.Ciudad.Nombre}}).ToListAsync());
    [HttpGet("sectores-urbanos/{id:int}")]
    [HttpHead("sectores-urbanos/{id:int}")]
    public async Task<IActionResult> Sectors(int id)=>Ok(await db.SectoresUrbanos.AsNoTracking().Where(x=>x.Estado && x.DistritoId==id).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Nombre,x.DistritoId,x.Tipo,x.Uv,x.Manzano,x.Estado}).ToListAsync());
    [HttpGet("imagenes/{id:guid}/{revision}")]
    [HttpHead("imagenes/{id:guid}/{revision}")]
    public async Task<IActionResult> Image(Guid id,string revision)
    {
        var row=await db.ImagenesPropiedades.AsNoTracking().SingleOrDefaultAsync(x=>x.PublicId==id && x.ContentHash==revision && x.Publicada && x.Propiedad.Activo);
        if(row?.StorageKey is null)return NotFound();
        Response.Headers.CacheControl="public, no-cache, must-revalidate";
        Response.Headers["X-Content-Type-Options"]="nosniff";
        var path=media.PathFor(row.StorageKey);
        return System.IO.File.Exists(path)?PhysicalFile(path,row.ContentType ?? "application/octet-stream"):NotFound();
    }
}
