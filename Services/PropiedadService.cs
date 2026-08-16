using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class PropiedadService(ContextDatabase db) : IPropiedadService
{
    private static PropiedadDTO Map(Propiedad p) => new()
    {
        Id = p.Id, Codigo = p.Codigo, Tipo = p.Tipo, PrecioVenta = p.PrecioVenta, Moneda = p.Moneda,
        SuperficieM2 = p.SuperficieM2, SuperficieConstruidaM2 = p.SuperficieConstruidaM2,
        FrenteMts = p.FrenteMts, FondoMts = p.FondoMts,
        Habitaciones = p.Habitaciones, Banos = p.Banos, EsEsquina = p.EsEsquina,
        Direccion = p.Direccion, NroLote = p.NroLote,
        ColindaNorte = p.ColindaNorte, ColindaSur = p.ColindaSur,
        ColindaEste = p.ColindaEste, ColindaOeste = p.ColindaOeste,
        Estado = p.Estado, Activo = p.Activo, EsDestacado = p.EsDestacado,
        SectorUrbanoId = p.SectorUrbanoId,
        UbicacionId = p.UbicacionId,
        SectorUrbano = p.SectorUrbano is null ? null : new SectorUrbanoDTO
        {
            Id = p.SectorUrbano.Id, DistritoId = p.SectorUrbano.DistritoId,
            Nombre = p.SectorUrbano.Nombre, Tipo = p.SectorUrbano.Tipo,
            Uv = p.SectorUrbano.Uv, Manzano = p.SectorUrbano.Manzano, Estado = p.SectorUrbano.Estado,
            Distrito = p.SectorUrbano.Distrito is null ? null : new DistritoBasicoDTO
            {
                Id = p.SectorUrbano.Distrito.Id,
                CiudadId = p.SectorUrbano.Distrito.CiudadId,
                Nombre = p.SectorUrbano.Distrito.Nombre,
                Ciudad = p.SectorUrbano.Distrito.Ciudad is null ? null : new CiudadBasicoDTO
                {
                    Id = p.SectorUrbano.Distrito.Ciudad.Id,
                    Nombre = p.SectorUrbano.Distrito.Ciudad.Nombre,
                    Departamento = p.SectorUrbano.Distrito.Ciudad.Departamento
                }
            }
        },
        Ubicacion = p.Ubicacion is null ? null : new UbicacionDTO
        {
            Id = p.Ubicacion.Id, Referencia = p.Ubicacion.Referencia,
            UrlMaps = p.Ubicacion.UrlMaps, Longitud = p.Ubicacion.Longitud, Latitud = p.Ubicacion.Latitud
        },
        Propietarios = p.Propietarios.Select(pr => new PropietarioDTO
        {
            Id = pr.Id, Tipo = pr.Tipo, Ci = pr.Ci, LugarExpedicion = pr.LugarExpedicion,
            NombreCompleto = pr.NombreCompleto, NombreEmpresa = pr.NombreEmpresa,
            Nit = pr.Nit, Telefono = pr.Telefono, Correo = pr.Correo,
            Direccion = pr.Direccion, Estado = pr.Estado
        }).ToList(),
        Caracteristicas = p.Caracteristicas.Select(c => new CaracteristicaDTO
        {
            Id = c.Id, Nombre = c.Nombre, Tipo = c.Tipo, Estado = c.Estado
        }).ToList(),
        Imagenes = p.Imagenes.Select(i => new ImagenPropiedadDTO
        {
            Id = i.Id, PropiedadId = i.PropiedadId, Url = i.Url, EsPrincipal = i.EsPrincipal
        }).ToList()
    };

    private IQueryable<Propiedad> WithIncludes() =>
        db.Propiedades
            .Include(p => p.SectorUrbano).ThenInclude(s => s.Distrito).ThenInclude(d => d.Ciudad)
            .Include(p => p.Ubicacion)
            .Include(p => p.Propietarios)
            .Include(p => p.Caracteristicas)
            .Include(p => p.Imagenes);

    public async Task<PagedResult<PropiedadDTO>> GetAllAsync(string? search, int? ciudadId, int? distritoId, int page, int perPage)
    {
        var query = WithIncludes().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => (p.Codigo != null && p.Codigo.Contains(search))
                || p.Propietarios.Any(pr => pr.NombreCompleto.Contains(search)
                    || (pr.NombreEmpresa != null && pr.NombreEmpresa.Contains(search))));

        if (ciudadId.HasValue)
            query = query.Where(p => p.SectorUrbano.Distrito.CiudadId == ciudadId.Value);

        if (distritoId.HasValue)
            query = query.Where(p => p.SectorUrbano.DistritoId == distritoId.Value);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(p => p.Id)
            .Skip((page - 1) * perPage).Take(perPage).Select(p => Map(p)).ToListAsync();

        return new PagedResult<PropiedadDTO>
        {
            Data = items, Total = total, CurrentPage = page,
            PerPage = perPage, LastPage = (int)Math.Ceiling((double)total / perPage)
        };
    }

    public async Task<PropiedadDTO?> GetByIdAsync(int id)
    {
        var p = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        return p is null ? null : Map(p);
    }

    public async Task<string> SiguienteCodigoAsync()
    {
        var codigos = await db.Propiedades
            .Where(p => p.Codigo != null)
            .Select(p => p.Codigo!)
            .ToListAsync();

        var max = codigos
            .Where(c => c.All(char.IsDigit))
            .Select(c => int.TryParse(c, out var n) ? n : 0)
            .DefaultIfEmpty(0).Max();

        return (max + 1).ToString("D4");
    }

    public async Task<PropiedadDTO> CreateAsync(PropiedadRequest request)
    {
        var propietarios = await db.Propietarios.Where(p => request.PropietarioIds.Contains(p.Id)).ToListAsync();
        var caracteristicas = await db.Caracteristicas.Where(c => request.Caracteristicas.Contains(c.Id)).ToListAsync();

        var propiedad = new Propiedad
        {
            SectorUrbanoId = request.SectorUrbanoId, UbicacionId = request.UbicacionId,
            Tipo = request.Tipo, PrecioVenta = request.PrecioVenta, Moneda = request.Moneda,
            SuperficieM2 = request.SuperficieM2, SuperficieConstruidaM2 = request.SuperficieConstruidaM2,
            FrenteMts = request.FrenteMts, FondoMts = request.FondoMts,
            Habitaciones = request.Habitaciones, Banos = request.Banos, EsEsquina = request.EsEsquina,
            Direccion = request.Direccion, NroLote = request.NroLote,
            ColindaNorte = request.ColindaNorte, ColindaSur = request.ColindaSur,
            ColindaEste = request.ColindaEste, ColindaOeste = request.ColindaOeste,
            Estado = request.Estado, Activo = request.Activo,
            Propietarios = propietarios, Caracteristicas = caracteristicas,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };

        propiedad.Codigo = await SiguienteCodigoAsync();
        db.Propiedades.Add(propiedad);
        await db.SaveChangesAsync();

        var saved = await WithIncludes().FirstAsync(p => p.Id == propiedad.Id);
        return Map(saved);
    }

    public async Task<PropiedadDTO?> UpdateAsync(int id, PropiedadRequest request)
    {
        var propiedad = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        if (propiedad is null) return null;

        propiedad.SectorUrbanoId = request.SectorUrbanoId; propiedad.UbicacionId = request.UbicacionId;
        propiedad.Tipo = request.Tipo; propiedad.PrecioVenta = request.PrecioVenta; propiedad.Moneda = request.Moneda;
        propiedad.SuperficieM2 = request.SuperficieM2; propiedad.SuperficieConstruidaM2 = request.SuperficieConstruidaM2;
        propiedad.FrenteMts = request.FrenteMts; propiedad.FondoMts = request.FondoMts;
        propiedad.Habitaciones = request.Habitaciones; propiedad.Banos = request.Banos; propiedad.EsEsquina = request.EsEsquina;
        propiedad.Direccion = request.Direccion; propiedad.NroLote = request.NroLote;
        propiedad.ColindaNorte = request.ColindaNorte; propiedad.ColindaSur = request.ColindaSur;
        propiedad.ColindaEste = request.ColindaEste; propiedad.ColindaOeste = request.ColindaOeste;
        propiedad.Estado = request.Estado; propiedad.Activo = request.Activo;
        if (request.Codigo != null) propiedad.Codigo = request.Codigo;
        propiedad.UpdatedAt = DateTime.UtcNow;

        var propietarios = await db.Propietarios.Where(p => request.PropietarioIds.Contains(p.Id)).ToListAsync();
        propiedad.Propietarios.Clear();
        foreach (var pr in propietarios) propiedad.Propietarios.Add(pr);

        var caracteristicas = await db.Caracteristicas.Where(c => request.Caracteristicas.Contains(c.Id)).ToListAsync();
        propiedad.Caracteristicas.Clear();
        foreach (var c in caracteristicas) propiedad.Caracteristicas.Add(c);

        await db.SaveChangesAsync();
        var saved = await WithIncludes().FirstAsync(p => p.Id == id);
        return Map(saved);
    }

    public async Task<bool> ToggleActivoAsync(int id)
    {
        var p = await db.Propiedades.FindAsync(id);
        if (p is null) return false;
        p.Activo = !p.Activo; p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<PropiedadDTO?> SyncCaracteristicasAsync(int id, List<int> caracteristicaIds)
    {
        var propiedad = await WithIncludes().FirstOrDefaultAsync(p => p.Id == id);
        if (propiedad is null) return null;
        var caracteristicas = await db.Caracteristicas.Where(c => caracteristicaIds.Contains(c.Id)).ToListAsync();
        propiedad.Caracteristicas.Clear();
        foreach (var c in caracteristicas) propiedad.Caracteristicas.Add(c);
        propiedad.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(propiedad);
    }
}
