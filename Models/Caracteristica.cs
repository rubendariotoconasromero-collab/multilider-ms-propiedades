namespace MSMultilider.Propiedades.Models;

public class Caracteristica
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Tipo { get; set; }
    public bool Estado { get; set; } = true;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Propiedad> Propiedades { get; set; } = [];
}
