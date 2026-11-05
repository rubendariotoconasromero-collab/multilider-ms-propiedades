using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class CiudadService(ContextDatabase db) : ICiudadService
{
    private static CiudadDTO Map(Ciudad c) => new()
    {
        Id = c.Id, Nombre = c.Nombre, Departamento = c.Departamento, Estado = c.Estado
    };

    public async Task<PagedResult<CiudadDTO>> GetPagedAsync(string? search, int page, int perPage)
    {
        var query = db.Ciudades.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Nombre.Contains(search)
                || (c.Departamento != null && c.Departamento.Contains(search)));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(c => c.Id)
            .Skip((page - 1) * perPage).Take(perPage)
            .Select(c => Map(c)).ToListAsync();

        return new PagedResult<CiudadDTO>
        {
            Data = items, Total = total, CurrentPage = page,
            PerPage = perPage, LastPage = Math.Max(1, (int)Math.Ceiling((double)total / perPage))
        };
    }

    public async Task<List<CiudadDTO>> GetAllAsync() =>
        await db.Ciudades.OrderBy(c => c.Nombre).Select(c => Map(c)).ToListAsync();

    public async Task<CiudadDTO?> GetByIdAsync(int id)
    {
        var c = await db.Ciudades.FindAsync(id);
        return c is null ? null : Map(c);
    }

    public async Task<CiudadDTO> CreateAsync(CiudadRequest request)
    {
        var ciudad = new Ciudad
        {
            Nombre = request.Nombre,
            Departamento = request.Departamento,
            Estado = request.Estado ?? true, CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Ciudades.Add(ciudad);
        await db.SaveChangesAsync();
        return Map(ciudad);
    }

    public async Task<CiudadDTO?> UpdateAsync(int id, CiudadRequest request)
    {
        var ciudad = await db.Ciudades.FindAsync(id);
        if (ciudad is null) return null;
        ciudad.Nombre = request.Nombre;
        ciudad.Departamento = request.Departamento;
        ciudad.Estado = request.Estado ?? ciudad.Estado;
        ciudad.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(ciudad);
    }

    public async Task<bool> ToggleEstadoAsync(int id)
    {
        var ciudad = await db.Ciudades.FindAsync(id);
        if (ciudad is null) return false;
        ciudad.Estado = !ciudad.Estado;
        ciudad.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
