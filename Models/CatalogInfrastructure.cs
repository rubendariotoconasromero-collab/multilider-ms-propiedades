namespace MSMultilider.Propiedades.Models;

public sealed class CatalogMutex { public int Id { get; set; } = 1; public long Codigo { get; set; } }
public sealed class CatalogCommand
{
    public string Key { get; set; } = "";
    public string Owner { get; set; } = "";
    public Guid CommandId { get; set; }
    public string RequestHash { get; set; } = "";
    public string Result { get; set; } = "{}";
    public string RequiredPermission { get; set; } = "";
    public int Status { get; set; }
    public string? ETag { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public sealed class CatalogReservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int PropiedadId { get; set; }
    public Propiedad Propiedad { get; set; } = null!;
    public string Origin { get; set; } = "comercial";
    public Guid OperationId { get; set; }
    public string ActorIssuer { get; set; } = "";
    public string ActorSubject { get; set; } = "";
    public long FencingToken { get; set; }
    public string Estado { get; set; } = "Retenida";
    public bool Vigente { get; set; } = true;
    public DateTime ExpiresAt { get; set; }
    public decimal PrecioVenta { get; set; }
    public string Moneda { get; set; } = "";
    public string PriceVersion { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public sealed class MediaCleanup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string StorageKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
