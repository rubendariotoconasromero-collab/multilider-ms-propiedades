namespace MSMultilider.Propiedades.Models;

public class Ubicacion
{
    public int Id { get; set; }
    public string? Referencia { get; set; }
    public string? UrlMaps { get; set; }
    public double? Longitud { get; set; }
    public double? Latitud { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Propiedad? Propiedad { get; set; }
}
