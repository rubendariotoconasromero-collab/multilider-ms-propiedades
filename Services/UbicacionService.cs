using MSMultilider.Propiedades.Infrastructure;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class UbicacionService(ContextDatabase db,IHttpContextAccessor accessor) : IUbicacionService
{
    private static UbicacionDTO Map(Ubicacion u) => new()
    {
        Id = u.Id, Referencia = u.Referencia, UrlMaps = u.UrlMaps,
        Longitud = u.Longitud, Latitud = u.Latitud
    };

    public async Task<UbicacionDTO> CreateAsync(UbicacionRequest request)
    {
        var u = new Ubicacion
        {
            Referencia = request.Referencia, UrlMaps = request.UrlMaps,
            Longitud = request.Longitud, Latitud = request.Latitud,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.Ubicaciones.Add(u);
        await db.SaveChangesAsync();
        return Map(u);
    }

    public async Task<UbicacionDTO?> UpdateAsync(int id, UbicacionRequest request)
    {
        var u = await db.Ubicaciones.FindAsync(id);
        if (u is null) return null;
        if(CatalogFields.Has(accessor,"referencia"))u.Referencia=request.Referencia;
        if(CatalogFields.Has(accessor,"url_maps"))u.UrlMaps=request.UrlMaps?.Replace("$","");
        if(CatalogFields.Has(accessor,"longitud"))u.Longitud=request.Longitud;
        if(CatalogFields.Has(accessor,"latitud"))u.Latitud=request.Latitud;
        u.UpdatedAt = DateTime.UtcNow;
        var property = await db.Propiedades.SingleOrDefaultAsync(x=>x.UbicacionId==id);
        if(property is not null) property.UpdatedAt=DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(u);
    }
}
