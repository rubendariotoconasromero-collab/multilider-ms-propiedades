namespace MSMultilider.Propiedades.Models;

public class Ciudad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Departamento { get; set; }
    public bool Estado { get; set; } = true;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Distrito> Distritos { get; set; } = [];
}
