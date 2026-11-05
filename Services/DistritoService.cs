using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class DistritoService(ContextDatabase db) : IDistritoService
{
    private static DistritoDTO Map(Distrito d) => new()
    {
        Id = d.Id,
        CiudadId = d.CiudadId,
        Nombre = d.Nombre,
        Estado = d.Estado,
        CreatedAt = d.CreatedAt,
        Ciudad = d.Ciudad is null ? null : new CiudadBasicoDTO
        {
            Id = d.Ciudad.Id, Nombre = d.Ciudad.Nombre, Departamento = d.Ciudad.Departamento
        }
    };

    private IQueryable<Distrito> WithIncludes() =>
        db.Distritos.Include(d => d.Ciudad);

    public async Task<PagedResult<DistritoDTO>> GetPagedAsync(string? search, int? ciudadId, int page, int perPage)
    {
        var query = WithIncludes().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.Nombre.Contains(search)
                || (d.Ciudad != null && d.Ciudad.Nombre.Contains(search)));
        if (ciudadId.HasValue)
            query = query.Where(d => d.CiudadId == ciudadId.Value);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(d => d.Id)
            .Skip((page - 1) * perPage).Take(perPage)
            .Select(d => Map(d)).ToListAsync();

        return new PagedResult<DistritoDTO>
        {
            Data = items, Total = total, CurrentPage = page,
            PerPage = perPage, LastPage = Math.Max(1, (int)Math.Ceiling((double)total / perPage))
        };
    }

    public async Task<List<DistritoDTO>> GetByCiudadAsync(int ciudadId) =>
        await WithIncludes().Where(d => d.CiudadId == ciudadId)
            .OrderBy(d => d.Nombre).Select(d => Map(d)).ToListAsync();

    public async Task<DistritoDTO?> GetByIdAsync(int id)
    {
        var d = await WithIncludes().FirstOrDefaultAsync(d => d.Id == id);
        return d is null ? null : Map(d);
    }

    public async Task<DistritoDTO> CreateAsync(DistritoRequest request)
    {
        var distrito = new Distrito { CiudadId = request.CiudadId, Nombre = request.Nombre, Estado = request.Estado ?? true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.Distritos.Add(distrito);
        await db.SaveChangesAsync();
        var saved = await WithIncludes().FirstAsync(d => d.Id == distrito.Id);
        return Map(saved);
    }

    public async Task<DistritoDTO?> UpdateAsync(int id, DistritoRequest request)
    {
        var distrito = await db.Distritos.FindAsync(id);
        if (distrito is null) return null;
        distrito.CiudadId = request.CiudadId;
        distrito.Nombre = request.Nombre;
        distrito.Estado = request.Estado ?? distrito.Estado;
        distrito.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        var saved = await WithIncludes().FirstAsync(d => d.Id == id);
        return Map(saved);
    }

    public async Task<bool> ToggleEstadoAsync(int id)
    {
        var distrito = await db.Distritos.FindAsync(id);
        if (distrito is null) return false;
        distrito.Estado = !distrito.Estado;
        distrito.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
