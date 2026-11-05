using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Infrastructure;

public sealed class CatalogValidation(ContextDatabase db) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var name in new[] { "page", "perPage" })
            if (context.ActionArguments.TryGetValue(name, out var value) && value is int n)
                CatalogException.Require(n >= 1 && n <= (name == "perPage" ? 1000 : 1000000), name == "perPage" ? "per_page" : name, "Fuera de rango.");
        var id = context.RouteData.Values.TryGetValue("id", out var raw) && int.TryParse(raw?.ToString(), out var number) ? number : 0;
        if(id>0 && HttpMethods.IsPut(context.HttpContext.Request.Method) && context.ActionArguments.Values.Any(x=>x is PropiedadRequest)) {
            var current=await db.Propiedades.AsNoTracking().Where(x=>x.Id==id).Select(x=>x.Version).SingleOrDefaultAsync();
            if(current is not null) CatalogProtocol.Match(context.HttpContext,current);
        }
        foreach (var value in context.ActionArguments.Values)
        {
            switch (value)
            {
                case CiudadRequest r:
                    Text(r.Nombre, "nombre", 255, true); Text(r.Departamento, "departamento", 255, true); break;
                case DistritoRequest r:
                    Text(r.Nombre, "nombre", 255, true);
                    CatalogException.Require(await db.Ciudades.AnyAsync(x => x.Id == r.CiudadId), "ciudad_id", "Ciudad inexistente."); break;
                case SectorUrbanoRequest r:
                    Text(r.Nombre, "nombre", 150, true); Text(r.Uv, "uv", 20); Text(r.Manzano, "manzano", 20);
                    CatalogException.Require(r.Tipo is "Barrio" or "Urbanización" or "Condominio", "tipo", "Tipo inválido.");
                    CatalogException.Require(await db.Distritos.AnyAsync(x => x.Id == r.DistritoId), "distrito_id", "Distrito inexistente."); break;
                case CaracteristicaRequest r:
                    Text(r.Nombre, "nombre", 255, true); Text(r.Tipo, "tipo", 100);
                    CatalogException.Require(!await db.Caracteristicas.AnyAsync(x => x.Id != id && x.Nombre == r.Nombre), "nombre", "Nombre ya registrado."); break;
                case PropietarioRequest r:
                    CatalogException.Require(r.Tipo is "persona_natural" or "empresa", "tipo", "Tipo inválido.");
                    Text(r.NombreCompleto, "nombre_completo", 255, true);
                    Text(r.NombreEmpresa, "nombre_empresa", 255, r.Tipo == "empresa");
                    Text(r.Ci, "ci", 50); Text(r.LugarExpedicion, "lugar_expedicion", 20); Text(r.Nit, "nit", 50);
                    Text(r.Telefono, "telefono", 50); Text(r.Direccion, "direccion", 255); Text(r.Correo, "correo", 255);
                    CatalogException.Require(string.IsNullOrEmpty(r.Correo) || new EmailAddressAttribute().IsValid(r.Correo), "correo", "Correo inválido.");
                    CatalogException.Require(string.IsNullOrWhiteSpace(r.Ci) || !await db.Propietarios.AnyAsync(x => x.Id != id && x.Ci == r.Ci.Trim()), "ci", "CI ya registrado."); break;
                case UbicacionRequest r: Location(r); break;
                case PropiedadRequest r: await Property(r, id); break;
                case SyncCaracteristicasRequest r:
                    await References(r.CaracteristicaIds, "caracteristica_ids", db.Caracteristicas.Select(x => x.Id)); break;
            }
        }
        await next();
    }
    public static void Text(string? value, string field, int max, bool required = false) =>
        CatalogException.Require((!required || !string.IsNullOrWhiteSpace(value)) && (value?.Length ?? 0) <= max, field, "Valor requerido o longitud inválida.");
    public static void Location(UbicacionRequest r)
    {
        Text(r.Referencia, "referencia", 255);
        CatalogException.Require(string.IsNullOrEmpty(r.UrlMaps) || Uri.TryCreate(r.UrlMaps, UriKind.Absolute, out var u) && u.Scheme is "http" or "https", "url_maps", "URL inválida.");
        CatalogException.Require(r.Latitud is null || double.IsFinite(r.Latitud.Value) && r.Latitud >= -90 && r.Latitud <= 90, "latitud", "Latitud inválida.");
        CatalogException.Require(r.Longitud is null || double.IsFinite(r.Longitud.Value) && r.Longitud >= -180 && r.Longitud <= 180, "longitud", "Longitud inválida.");
    }
    private static async Task References(List<int>? ids, string field, IQueryable<int> source, bool required = false)
    {
        CatalogException.Require(ids is not null && (!required || ids.Count > 0), field, "Selecciona las referencias.");
        CatalogException.Require(ids!.All(x => x > 0) && ids!.Distinct().Count() == ids!.Count && await source.CountAsync(x => ids!.Contains(x)) == ids!.Count, field, "Referencia inexistente o repetida.");
    }
    private async Task Property(PropiedadRequest r, int id)
    {
        await References(r.PropietarioIds, "propietario_ids", db.Propietarios.Select(x => x.Id), true);
        if (r.Caracteristicas is not null) await References(r.Caracteristicas, "caracteristicas", db.Caracteristicas.Select(x => x.Id));
        CatalogException.Require(await db.SectoresUrbanos.AnyAsync(x => x.Id == r.SectorUrbanoId), "sector_urbano_id", "Sector inexistente.");
        Text(r.Tipo, "tipo", 100, true); Text(r.Codigo, "codigo", 100); Text(r.Direccion, "direccion", 255); Text(r.NroLote, "nro_lote", 50);
        foreach (var v in new[] { r.ColindaNorte, r.ColindaSur, r.ColindaEste, r.ColindaOeste }) Text(v, "colindancias", 255);
        CatalogException.Require(r.Moneda is "BOB" or "USD", "moneda", "Usa BOB o USD.");
        CatalogException.Require(r.PrecioVenta == decimal.Round(r.PrecioVenta,2) && r.PrecioVenta >= 0 && r.PrecioVenta <= 9999999999999999.99m, "precio_venta", "Precio inválido.");
        foreach (var value in new decimal?[] { r.SuperficieM2, r.SuperficieConstruidaM2, r.FrenteMts, r.FondoMts })
            CatalogException.Require(value is null || value == decimal.Round(value.Value,2) && value >= 0 && value <= 99999999.99m, "superficie_m2", "Medida inválida.");
        CatalogException.Require((r.Habitaciones is null || r.Habitaciones >= 0) && (r.Banos is null || r.Banos >= 0), "habitaciones", "Cantidad inválida.");
        CatalogException.Require(string.IsNullOrEmpty(r.Codigo) || !await db.Propiedades.AnyAsync(x => x.Id != id && x.Codigo == r.Codigo), "codigo", "Código duplicado.");
        CatalogException.Require(r.Ubicacion is null || r.UbicacionId is null || id > 0 && await db.Propiedades.AnyAsync(x => x.Id == id && x.UbicacionId == r.UbicacionId), "ubicacion_id", "Ubicación incompatible con guardado agregado.");
        if (r.Ubicacion is not null) Location(r.Ubicacion);
        if (r.UbicacionId is int location)
            CatalogException.Require(await db.Ubicaciones.AnyAsync(x => x.Id == location) && !await db.Propiedades.AnyAsync(x => x.Id != id && x.UbicacionId == location), "ubicacion_id", "Ubicación inexistente o asignada a otra propiedad.");
    }
}
