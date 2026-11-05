namespace MSMultilider.Propiedades.DTOs;

// ── Ciudades ──────────────────────────────────────────────────────────────────
public class CiudadDTO
{
    public int Id { get; init; }
    public string Nombre { get; init; } = "";
    public string? Departamento { get; init; }
    public bool Estado { get; init; }
}
public record CiudadRequest(string Nombre, string? Departamento, bool? Estado = null);

// ── Nested helpers ────────────────────────────────────────────────────────────
public class CiudadBasicoDTO
{
    public int Id { get; init; }
    public string Nombre { get; init; } = "";
    public string? Departamento { get; init; }
}

public class DistritoBasicoDTO
{
    public int Id { get; init; }
    public int CiudadId { get; init; }
    public string Nombre { get; init; } = "";
    public CiudadBasicoDTO? Ciudad { get; init; }
}

// ── Distritos ─────────────────────────────────────────────────────────────────
public class DistritoDTO
{
    public int Id { get; init; }
    public int CiudadId { get; init; }
    public string Nombre { get; init; } = "";
    public bool Estado { get; init; }
    public DateTime? CreatedAt { get; init; }
    public CiudadBasicoDTO? Ciudad { get; init; }
}
public record DistritoRequest(int CiudadId, string Nombre, bool? Estado = null);

// ── Sectores Urbanos ──────────────────────────────────────────────────────────
public class SectorUrbanoDTO
{
    public DateTime? CreatedAt { get; init; }
    public int Id { get; init; }
    public int DistritoId { get; init; }
    public string Nombre { get; init; } = "";
    public string? Tipo { get; init; }
    public string? Uv { get; init; }
    public string? Manzano { get; init; }
    public bool Estado { get; init; }
    public DistritoBasicoDTO? Distrito { get; init; }
}
public record SectorUrbanoRequest(int DistritoId, string Nombre, string? Tipo, string? Uv, string? Manzano, bool? Estado = null);

// ── Propietarios ──────────────────────────────────────────────────────────────
public class PropietarioDTO
{
    public int Id { get; init; }
    public string Tipo { get; init; } = "";
    public string? Ci { get; init; }
    public string? LugarExpedicion { get; init; }
    public string NombreCompleto { get; init; } = "";
    public string? NombreEmpresa { get; init; }
    public string? Nit { get; init; }
    public string? Telefono { get; init; }
    public string? Correo { get; init; }
    public string? Direccion { get; init; }
    public bool Estado { get; init; }
}
public record PropietarioRequest(
    string Tipo, string? Ci, string? LugarExpedicion, string NombreCompleto,
    string? NombreEmpresa, string? Nit, string? Telefono, string? Correo,
    string? Direccion, bool? Estado = null);

// ── Ubicaciones ───────────────────────────────────────────────────────────────
public class UbicacionDTO
{
    public int Id { get; init; }
    public string? Referencia { get; init; }
    public string? UrlMaps { get; init; }
    public double? Longitud { get; init; }
    public double? Latitud { get; init; }
}
public record UbicacionRequest(string? Referencia, string? UrlMaps, double? Longitud, double? Latitud);

// ── Características ───────────────────────────────────────────────────────────
public class CaracteristicaDTO
{
    public int Id { get; init; }
    public string Nombre { get; init; } = "";
    public string? Tipo { get; init; }
    public bool Estado { get; init; }
}
public record CaracteristicaRequest(string Nombre, string? Tipo, bool? Estado = null);

// ── Imágenes ──────────────────────────────────────────────────────────────────
public class ImagenPropiedadDTO
{
    public int Id { get; init; }
    public int PropiedadId { get; init; }
    public string Url { get; init; } = "";
    public bool EsPrincipal { get; init; }
    public string? PreviewUrl { get; init; }
    public Guid PublicId { get; init; }
}

// ── Propiedades ───────────────────────────────────────────────────────────────
public class PropiedadDTO
{
    public Dictionary<string,string> DecimalValues { get; init; } = [];
    public string Version { get; init; } = "";
    public object Capabilities { get; init; } = new { can_edit_estado = false, reservation_protocol = "catalogo-v1" };
    public int Id { get; init; }
    public string? Codigo { get; init; }
    public string Tipo { get; init; } = "";
    public decimal PrecioVenta { get; init; }
    public string Moneda { get; init; } = "";
    public decimal SuperficieM2 { get; init; }
    public decimal? SuperficieConstruidaM2 { get; init; }
    public decimal? FrenteMts { get; init; }
    public decimal? FondoMts { get; init; }
    public int? Habitaciones { get; init; }
    public int? Banos { get; init; }
    public bool EsEsquina { get; init; }
    public string? Direccion { get; init; }
    public string? NroLote { get; init; }
    public string? ColindaNorte { get; init; }
    public string? ColindaSur { get; init; }
    public string? ColindaEste { get; init; }
    public string? ColindaOeste { get; init; }
    public string Estado { get; init; } = "";
    public bool Activo { get; init; }
    public bool EsDestacado { get; init; }
    public int? SectorUrbanoId { get; init; }
    public int? UbicacionId { get; init; }
    public SectorUrbanoDTO? SectorUrbano { get; init; }
    public UbicacionDTO? Ubicacion { get; init; }
    public List<PropietarioDTO> Propietarios { get; init; } = [];
    public List<CaracteristicaDTO> Caracteristicas { get; init; } = [];
    public List<ImagenPropiedadDTO> Imagenes { get; init; } = [];
}

public class PropiedadRequest
{
    public List<int> PropietarioIds { get; set; } = [];
    [System.Text.Json.Serialization.JsonRequired] public int SectorUrbanoId { get; set; }
    public int? UbicacionId { get; set; }
    [System.Text.Json.Serialization.JsonRequired] public string Tipo { get; set; } = string.Empty;
    public string? Codigo { get; set; }
    [System.Text.Json.Serialization.JsonRequired] public decimal PrecioVenta { get; set; }
    [System.Text.Json.Serialization.JsonRequired] public string Moneda { get; set; } = "USD";
    [System.Text.Json.Serialization.JsonRequired] public decimal SuperficieM2 { get; set; }
    public decimal? SuperficieConstruidaM2 { get; set; }
    public decimal? FrenteMts { get; set; }
    public decimal? FondoMts { get; set; }
    public int? Habitaciones { get; set; }
    public int? Banos { get; set; }
    public bool EsEsquina { get; set; }
    public string? Direccion { get; set; }
    public string? NroLote { get; set; }
    public string? ColindaNorte { get; set; }
    public string? ColindaSur { get; set; }
    public string? ColindaEste { get; set; }
    public string? ColindaOeste { get; set; }
    public string? Estado { get; set; }
    public bool Activo { get; set; } = true;
    public List<int>? Caracteristicas { get; set; }
    public UbicacionRequest? Ubicacion { get; set; }
}

public class SyncCaracteristicasRequest
{
    [System.Text.Json.Serialization.JsonRequired] public List<int> CaracteristicaIds { get; set; } = [];
}

public class PagedResult<T>
{
    public List<T> Data { get; set; } = [];
    public int Total { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("current_page")]
    public int CurrentPage { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("per_page")]
    public int PerPage { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("last_page")]
    public int LastPage { get; set; }
}
