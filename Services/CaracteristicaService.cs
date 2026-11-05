using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class CaracteristicaService(ContextDatabase db) : ICaracteristicaService
{
    private static CaracteristicaDTO Map(Caracteristica c) => new()
    {
        Id = c.Id, Nombre = c.Nombre, Tipo = c.Tipo, Estado = c.Estado
    };

    public async Task<PagedResult<CaracteristicaDTO>> GetPagedAsync(string? search, string? tipo, int page, int perPage)
    {
        var query = db.Caracteristicas.Where(c => c.Estado);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Nombre.Contains(search));
        if (!string.IsNullOrWhiteSpace(tipo))
            query = query.Where(c => c.Tipo == tipo);

        var total = await query.CountAsync();
        var items = await query.OrderBy(c => c.Nombre)
            .Skip((page - 1) * perPage).Take(perPage)
            .Select(c => Map(c)).ToListAsync();

        return new PagedResult<CaracteristicaDTO>
        {
            Data = items, Total = total, CurrentPage = page,
            PerPage = perPage, LastPage = Math.Max(1, (int)Math.Ceiling((double)total / perPage))
        };
    }

    public async Task<List<CaracteristicaDTO>> GetAllAsync() =>
        await db.Caracteristicas.OrderBy(c => c.Nombre).Select(c => Map(c)).ToListAsync();

    public async Task<CaracteristicaDTO?> GetByIdAsync(int id)
    {
        var c = await db.Caracteristicas.FindAsync(id);
        return c is null ? null : Map(c);
    }

    public async Task<CaracteristicaDTO> CreateAsync(CaracteristicaRequest request)
    {
        var c = new Caracteristica { Nombre = request.Nombre, Tipo = request.Tipo, Estado = request.Estado ?? true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.Caracteristicas.Add(c);
        await db.SaveChangesAsync();
        return Map(c);
    }

    public async Task<CaracteristicaDTO?> UpdateAsync(int id, CaracteristicaRequest request)
    {
        var c = await db.Caracteristicas.FindAsync(id);
        if (c is null) return null;
        c.Nombre = request.Nombre; c.Tipo = request.Tipo ?? c.Tipo; c.Estado = request.Estado ?? c.Estado;
        c.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(c);
    }

    public async Task<bool> ToggleEstadoAsync(int id)
    {
        var c = await db.Caracteristicas.FindAsync(id);
        if (c is null) return false;
        c.Estado = !c.Estado; c.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
