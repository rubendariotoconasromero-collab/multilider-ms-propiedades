using MSMultilider.Propiedades.Infrastructure;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class SectorUrbanoService(ContextDatabase db,IHttpContextAccessor accessor) : ISectorUrbanoService
{
    private static SectorUrbanoDTO Map(SectorUrbano s) => new()
    {
        Id = s.Id, CreatedAt=s.CreatedAt,
        DistritoId = s.DistritoId,
        Nombre = s.Nombre,
        Tipo = s.Tipo,
        Uv = s.Uv,
        Manzano = s.Manzano,
        Estado = s.Estado,
        Distrito = s.Distrito is null ? null : new DistritoBasicoDTO
        {
            Id = s.Distrito.Id, CiudadId = s.Distrito.CiudadId, Nombre = s.Distrito.Nombre,
            Ciudad = s.Distrito.Ciudad is null ? null : new CiudadBasicoDTO
            {
                Id = s.Distrito.Ciudad.Id, Nombre = s.Distrito.Ciudad.Nombre,
                Departamento = s.Distrito.Ciudad.Departamento
            }
        }
    };

    private IQueryable<SectorUrbano> WithIncludes() =>
        db.SectoresUrbanos.Include(s => s.Distrito).ThenInclude(d => d.Ciudad);

    public async Task<PagedResult<SectorUrbanoDTO>> GetPagedAsync(string? search, int? distritoId, int page, int perPage)
    {
        var query = WithIncludes().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Nombre.Contains(search)
                || (s.Tipo != null && s.Tipo.Contains(search))
                || (s.Distrito != null && s.Distrito.Nombre.Contains(search)));
        if (distritoId.HasValue)
            query = query.Where(s => s.DistritoId == distritoId.Value);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(s => s.Id)
            .Skip((page - 1) * perPage).Take(perPage)
            .Select(s => Map(s)).ToListAsync();

        return new PagedResult<SectorUrbanoDTO>
        {
            Data = items, Total = total, CurrentPage = page,
            PerPage = perPage, LastPage = Math.Max(1, (int)Math.Ceiling((double)total / perPage))
        };
    }

    public async Task<List<SectorUrbanoDTO>> GetByDistritoAsync(int distritoId) =>
        await WithIncludes().Where(s => s.DistritoId == distritoId && s.Estado)
            .OrderBy(s => s.Nombre).Select(s => Map(s)).ToListAsync();

    public async Task<SectorUrbanoDTO?> GetByIdAsync(int id)
    {
        var s = await WithIncludes().FirstOrDefaultAsync(s => s.Id == id);
        return s is null ? null : Map(s);
    }

    public async Task<SectorUrbanoDTO> CreateAsync(SectorUrbanoRequest request)
    {
        var sector = new SectorUrbano
        {
            DistritoId = request.DistritoId, Nombre = request.Nombre,
            Tipo = request.Tipo, Uv = request.Uv, Manzano = request.Manzano,
            Estado = request.Estado ?? true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.SectoresUrbanos.Add(sector);
        await db.SaveChangesAsync();
        var saved = await WithIncludes().FirstAsync(s => s.Id == sector.Id);
        return Map(saved);
    }

    public async Task<SectorUrbanoDTO?> UpdateAsync(int id, SectorUrbanoRequest request)
    {
        var sector = await db.SectoresUrbanos.FindAsync(id);
        if (sector is null) return null;
        sector.DistritoId = request.DistritoId; sector.Nombre = request.Nombre;
        sector.Tipo = request.Tipo; if(CatalogFields.Has(accessor,"uv"))sector.Uv=request.Uv; if(CatalogFields.Has(accessor,"manzano"))sector.Manzano=request.Manzano;
        sector.Estado = request.Estado ?? sector.Estado;
        sector.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        var saved = await WithIncludes().FirstAsync(s => s.Id == id);
        return Map(saved);
    }

    public async Task<bool> ToggleEstadoAsync(int id)
    {
        var sector = await db.SectoresUrbanos.FindAsync(id);
        if (sector is null) return false;
        sector.Estado = !sector.Estado;
        sector.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
