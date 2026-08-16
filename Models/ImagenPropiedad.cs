namespace MSMultilider.Propiedades.Models;

public class ImagenPropiedad
{
    public int Id { get; set; }
    public int PropiedadId { get; set; }
    public string Url { get; set; } = string.Empty;
    public bool EsPrincipal { get; set; } = false;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Propiedad Propiedad { get; set; } = null!;
}
