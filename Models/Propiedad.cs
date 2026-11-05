namespace MSMultilider.Propiedades.Models;

public class Propiedad
{
    public int Id { get; set; }
    public byte[] Version { get; set; } = System.Security.Cryptography.RandomNumberGenerator.GetBytes(8);
    public long UltimoFence { get; set; }
    public int SectorUrbanoId { get; set; }
    public int? UbicacionId { get; set; }
    public string? Codigo { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public decimal PrecioVenta { get; set; }
    public string Moneda { get; set; } = "USD";
    public decimal SuperficieM2 { get; set; }
    public decimal? SuperficieConstruidaM2 { get; set; }
    public decimal? FrenteMts { get; set; }
    public decimal? FondoMts { get; set; }
    public int? Habitaciones { get; set; }
    public int? Banos { get; set; }
    public bool EsEsquina { get; set; } = false;
    public string? Direccion { get; set; }
    public string? NroLote { get; set; }
    public string? ColindaNorte { get; set; }
    public string? ColindaSur { get; set; }
    public string? ColindaEste { get; set; }
    public string? ColindaOeste { get; set; }
    public string Estado { get; set; } = "Disponible";
    public bool Activo { get; set; } = true;
    public bool EsDestacado { get; set; } = false;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public SectorUrbano SectorUrbano { get; set; } = null!;
    public Ubicacion? Ubicacion { get; set; }
    public ICollection<Propietario> Propietarios { get; set; } = [];
    public ICollection<Caracteristica> Caracteristicas { get; set; } = [];
    public ICollection<ImagenPropiedad> Imagenes { get; set; } = [];
}
