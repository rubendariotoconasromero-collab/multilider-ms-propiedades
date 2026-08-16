namespace MSMultilider.Propiedades.Models;

public class Distrito
{
    public int Id { get; set; }
    public int CiudadId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Estado { get; set; } = true;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Ciudad Ciudad { get; set; } = null!;
    public ICollection<SectorUrbano> SectoresUrbanos { get; set; } = [];
}
