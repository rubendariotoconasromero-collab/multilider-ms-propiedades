namespace MSMultilider.Propiedades.Models;

public class ImagenPropiedad
{
    public int Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public string? StorageKey { get; set; }
    public string? ContentHash { get; set; }
    public string? ContentType { get; set; }
    public long Size { get; set; }
    public bool Publicada { get; set; } = true;
    public int PropiedadId { get; set; }
    public string Url { get; set; } = string.Empty;
    public bool EsPrincipal { get; set; } = false;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Propiedad Propiedad { get; set; } = null!;
}
