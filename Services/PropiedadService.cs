using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;
using MSMultilider.Propiedades.Infrastructure;

namespace MSMultilider.Propiedades.Services;

public class PropiedadService(ContextDatabase db, IHttpContextAccessor accessor) : IPropiedadService
{
    public static PropiedadDTO Map(Propiedad p) => new()
    {
        DecimalValues = new Dictionary<string,decimal?> { ["precio_venta"]=p.PrecioVenta,["superficie_m2"]=p.SuperficieM2,
            ["superficie_construida_m2"]=p.SuperficieConstruidaM2,["frente_mts"]=p.FrenteMts,["fondo_mts"]=p.FondoMts }
            .Where(x=>x.Value.HasValue).ToDictionary(x=>x.Key,x=>x.Value!.Value.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)),
        Version = CatalogProtocol.Version(p.Version),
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
        Imagenes = p.Imagenes.Select(i => CatalogMedia.Metadata(i, p.Activo)).ToList()
    };

    public IQueryable<Propiedad> Query() => db.Propiedades.AsSplitQuery()
        .Include(p => p.SectorUrbano).ThenInclude(s => s.Distrito).ThenInclude(d => d.Ciudad)
        .Include(p => p.Ubicacion).Include(p => p.Propietarios).Include(p => p.Caracteristicas).Include(p => p.Imagenes);

    public async Task<PagedResult<PropiedadDTO>> GetAllAsync(string? search, int? ciudadId, int? distritoId, int page, int perPage)
    {
        var query = Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Codigo != null && p.Codigo.Contains(search)
            || p.Propietarios.Any(pr => pr.NombreCompleto.Contains(search) || pr.NombreEmpresa != null && pr.NombreEmpresa.Contains(search)));
        if (ciudadId.HasValue) query = query.Where(p => p.SectorUrbano.Distrito.CiudadId == ciudadId);
        if (distritoId.HasValue) query = query.Where(p => p.SectorUrbano.DistritoId == distritoId);
        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(p => p.Id).Skip((page-1)*perPage).Take(perPage).ToListAsync();
        return new() { Data=rows.Select(Map).ToList(), Total=total, CurrentPage=page, PerPage=perPage, LastPage=Math.Max(1,(int)Math.Ceiling(total/(double)perPage)) };
    }
    public async Task<PropiedadDTO?> GetByIdAsync(int id)
    {
        var property = await Query().AsNoTracking().SingleOrDefaultAsync(x => x.Id==id);
        return property is null ? null : Map(property);
    }
    public async Task<string> SiguienteCodigoAsync()
    {
        var counter = await db.CatalogMutex.SingleAsync(x => x.Id==1);
        if (counter.Codigo==0)
        {
            var codes = await db.Propiedades.Where(p=>p.Codigo!=null).Select(p=>p.Codigo!).ToListAsync();
            counter.Codigo=codes.Where(x=>x.Length>0 && x.All(char.IsAsciiDigit)).Select(x=>long.TryParse(x,out var n)?n:0).DefaultIfEmpty().Max();
        }
        if(counter.Codigo==long.MaxValue)throw new CatalogException("El correlativo requiere revisión.",409,"CATALOG_CONFLICT");
        counter.Codigo++;
        await db.SaveChangesAsync();
        return counter.Codigo.ToString("D4",System.Globalization.CultureInfo.InvariantCulture);
    }
    public async Task<PropiedadDTO> CreateAsync(PropiedadRequest request)
    {
        await using var owned=db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync() : null;
        if(owned is not null) await db.LockCatalog();
        if(request.Estado is not null && !request.Estado.Equals("Disponible",StringComparison.OrdinalIgnoreCase))
            throw new CatalogException("La disponibilidad se gestiona mediante reservas.",409,"DISPONIBILIDAD_GESTIONADA");
        var property=new Propiedad {Estado="Disponible",Codigo=await SiguienteCodigoAsync(),CreatedAt=DateTime.UtcNow};
        await Apply(property,request);
        db.Propiedades.Add(property);
        await db.SaveChangesAsync();
        if(owned is not null) await owned.CommitAsync();
        return (await GetByIdAsync(property.Id))!;
    }
    public async Task<PropiedadDTO?> UpdateAsync(int id,PropiedadRequest request)
    {
        var property=await db.LockProperty(id);
        if(property is null) return null;
        if(accessor.HttpContext is {} context) CatalogProtocol.Match(context,property.Version);
        if(request.Estado is not null && request.Estado!=property.Estado)
            throw new CatalogException("La disponibilidad se gestiona mediante reservas.",409,"DISPONIBILIDAD_GESTIONADA");
        var retained=await db.CatalogReservations.AnyAsync(x=>x.PropiedadId==id && x.Vigente);
        if(retained && (property.PrecioVenta!=request.PrecioVenta || property.Moneda!=request.Moneda || CatalogFields.Has(accessor,"activo") && !request.Activo && property.Activo && await db.CatalogReservations.AnyAsync(x=>x.PropiedadId==id && x.Vigente && x.Estado=="Retenida")))
            throw new CatalogException("La propiedad tiene una reserva vigente.",409,"RESERVA_EN_CONFLICTO");
        var full=await Query().SingleAsync(x=>x.Id==id);
        await Apply(full,request);
        if(CatalogFields.Has(accessor,"codigo")) {
            full.Codigo=request.Codigo;
            if(long.TryParse(request.Codigo,out var numeric) && request.Codigo!.All(char.IsAsciiDigit)){
                var counter=await db.CatalogMutex.SingleAsync(x=>x.Id==1);counter.Codigo=Math.Max(counter.Codigo,numeric);
            }
        }
        await db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }
    private async Task Apply(Propiedad p,PropiedadRequest r)
    {
        p.SectorUrbanoId=r.SectorUrbanoId;p.Tipo=r.Tipo;p.PrecioVenta=r.PrecioVenta;p.Moneda=r.Moneda;p.SuperficieM2=r.SuperficieM2;
        if(CatalogFields.Has(accessor,"superficie_construida_m2"))p.SuperficieConstruidaM2=r.SuperficieConstruidaM2;
        if(CatalogFields.Has(accessor,"frente_mts"))p.FrenteMts=r.FrenteMts;
        if(CatalogFields.Has(accessor,"fondo_mts"))p.FondoMts=r.FondoMts;
        if(CatalogFields.Has(accessor,"habitaciones"))p.Habitaciones=r.Habitaciones;
        if(CatalogFields.Has(accessor,"banos"))p.Banos=r.Banos;
        if(CatalogFields.Has(accessor,"es_esquina"))p.EsEsquina=r.EsEsquina;
        if(CatalogFields.Has(accessor,"direccion"))p.Direccion=r.Direccion;
        if(CatalogFields.Has(accessor,"nro_lote"))p.NroLote=r.NroLote;
        if(CatalogFields.Has(accessor,"colinda_norte"))p.ColindaNorte=r.ColindaNorte;
        if(CatalogFields.Has(accessor,"colinda_sur"))p.ColindaSur=r.ColindaSur;
        if(CatalogFields.Has(accessor,"colinda_este"))p.ColindaEste=r.ColindaEste;
        if(CatalogFields.Has(accessor,"colinda_oeste"))p.ColindaOeste=r.ColindaOeste;
        if(CatalogFields.Has(accessor,"activo"))p.Activo=r.Activo;
        p.UpdatedAt=DateTime.UtcNow;
        p.Propietarios.Clear();foreach(var owner in await db.Propietarios.Where(x=>r.PropietarioIds.Contains(x.Id)).ToListAsync())p.Propietarios.Add(owner);
        if(r.Caracteristicas is not null) {p.Caracteristicas.Clear();foreach(var feature in await db.Caracteristicas.Where(x=>r.Caracteristicas.Contains(x.Id)).ToListAsync())p.Caracteristicas.Add(feature);}
        if(r.Ubicacion is {} location)
        {
            var record=p.UbicacionId is int id ? await db.Ubicaciones.FindAsync(id) : null;
            record ??= new Ubicacion {CreatedAt=DateTime.UtcNow};
            if(CatalogFields.Has(accessor,"ubicacion.referencia"))record.Referencia=location.Referencia;
            if(CatalogFields.Has(accessor,"ubicacion.url_maps"))record.UrlMaps=location.UrlMaps?.Replace("$","");
            if(CatalogFields.Has(accessor,"ubicacion.latitud"))record.Latitud=location.Latitud;
            if(CatalogFields.Has(accessor,"ubicacion.longitud"))record.Longitud=location.Longitud;
            record.UpdatedAt=DateTime.UtcNow;
            p.Ubicacion=record;
        }
        else if(CatalogFields.Has(accessor,"ubicacion_id"))p.UbicacionId=r.UbicacionId;
    }
    public async Task<bool> ToggleActivoAsync(int id)
    {
        var property=await db.LockProperty(id);if(property is null)return false;
        if(await db.CatalogReservations.AnyAsync(x=>x.PropiedadId==id && x.Vigente && x.Estado=="Retenida"))
            throw new CatalogException("Cancela o reconcilia la reserva antes de ocultar la propiedad.",409,"RESERVA_EN_CONFLICTO");
        property.Activo=!property.Activo;property.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();return true;
    }
    public async Task<PropiedadDTO?> SyncCaracteristicasAsync(int id,List<int> ids)
    {
        var property=await Query().SingleOrDefaultAsync(x=>x.Id==id);if(property is null)return null;
        property.Caracteristicas.Clear();foreach(var item in await db.Caracteristicas.Where(x=>ids.Contains(x.Id)).ToListAsync())property.Caracteristicas.Add(item);
        property.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();return await GetByIdAsync(id);
    }
}
