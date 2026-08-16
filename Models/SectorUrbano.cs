namespace MSMultilider.Propiedades.Models;

public class SectorUrbano
{
    public int Id { get; set; }
    public int DistritoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Tipo { get; set; }
    public string? Uv { get; set; }
    public string? Manzano { get; set; }
    public bool Estado { get; set; } = true;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Distrito Distrito { get; set; } = null!;
    public ICollection<Propiedad> Propiedades { get; set; } = [];
}
