namespace MSMultilider.Propiedades.Models;

public class Propietario
{
    public int Id { get; set; }
    public string Tipo { get; set; } = "persona_natural";
    public string? Ci { get; set; }
    public string? LugarExpedicion { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? NombreEmpresa { get; set; }
    public string? Nit { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string? Direccion { get; set; }
    public bool Estado { get; set; } = true;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Propiedad> Propiedades { get; set; } = [];
}
