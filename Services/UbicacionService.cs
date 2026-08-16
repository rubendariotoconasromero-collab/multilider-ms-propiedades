using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class UbicacionService(ContextDatabase db) : IUbicacionService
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
        u.Referencia = request.Referencia; u.UrlMaps = request.UrlMaps;
        u.Longitud = request.Longitud; u.Latitud = request.Latitud;
        u.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(u);
    }
}
