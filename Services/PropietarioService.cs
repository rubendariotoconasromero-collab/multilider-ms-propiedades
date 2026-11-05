using MSMultilider.Propiedades.Infrastructure;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class PropietarioService(ContextDatabase db,IHttpContextAccessor accessor) : IPropietarioService
{
    private static PropietarioDTO Map(Propietario p) => new()
    {
        Id = p.Id, Tipo = p.Tipo, Ci = p.Ci, LugarExpedicion = p.LugarExpedicion,
        NombreCompleto = p.NombreCompleto, NombreEmpresa = p.NombreEmpresa,
        Nit = p.Nit, Telefono = p.Telefono, Correo = p.Correo,
        Direccion = p.Direccion, Estado = p.Estado
    };

    public async Task<PagedResult<PropietarioDTO>> GetAllAsync(string? search, string? tipo, int page, int perPage)
    {
        var query = db.Propietarios.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.NombreCompleto.Contains(search) || (p.Ci != null && p.Ci.Contains(search))
                || (p.NombreEmpresa != null && p.NombreEmpresa.Contains(search))
                || (p.Nit != null && p.Nit.Contains(search)));
        if (!string.IsNullOrWhiteSpace(tipo))
            query = query.Where(p => p.Tipo == tipo);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(p => p.Id)
            .Skip((page - 1) * perPage).Take(perPage).Select(p => Map(p)).ToListAsync();

        return new PagedResult<PropietarioDTO>
        {
            Data = items, Total = total, CurrentPage = page,
            PerPage = perPage, LastPage = Math.Max(1, (int)Math.Ceiling((double)total / perPage))
        };
    }

    public async Task<PropietarioDTO?> GetByIdAsync(int id)
    {
        var p = await db.Propietarios.FindAsync(id);
        return p is null ? null : Map(p);
    }

    public async Task<PropietarioDTO> CreateAsync(PropietarioRequest request)
    {
        var p = new Propietario
        {
            Tipo = request.Tipo, Ci = string.IsNullOrWhiteSpace(request.Ci) ? null : request.Ci.Trim(), LugarExpedicion = request.LugarExpedicion,
            NombreCompleto = request.NombreCompleto, NombreEmpresa = request.NombreEmpresa,
            Nit = request.Nit, Telefono = request.Telefono, Correo = request.Correo,
            Direccion = request.Direccion, Estado = request.Estado ?? true,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.Propietarios.Add(p);
        await db.SaveChangesAsync();
        return Map(p);
    }

    public async Task<PropietarioDTO?> UpdateAsync(int id, PropietarioRequest request)
    {
        var p = await db.Propietarios.FindAsync(id);
        if (p is null) return null;
        p.Tipo=request.Tipo;p.NombreCompleto=request.NombreCompleto;
        if(CatalogFields.Has(accessor,"ci"))p.Ci=string.IsNullOrWhiteSpace(request.Ci)?null:request.Ci.Trim();
        if(CatalogFields.Has(accessor,"lugar_expedicion"))p.LugarExpedicion=request.LugarExpedicion;
        if(CatalogFields.Has(accessor,"nombre_empresa"))p.NombreEmpresa=request.NombreEmpresa;
        if(CatalogFields.Has(accessor,"nit"))p.Nit=request.Nit;
        if(CatalogFields.Has(accessor,"telefono"))p.Telefono=request.Telefono;
        if(CatalogFields.Has(accessor,"correo"))p.Correo=request.Correo;
        if(CatalogFields.Has(accessor,"direccion"))p.Direccion=request.Direccion;
        p.Estado=request.Estado??p.Estado;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(p);
    }

    public async Task<bool> ToggleEstadoAsync(int id)
    {
        var p = await db.Propietarios.FindAsync(id);
        if (p is null) return false;
        p.Estado = !p.Estado;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
