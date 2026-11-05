using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MSMultilider.Propiedades.Data;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<ContextDatabase>
{
    public ContextDatabase CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<ContextDatabase>()
            .UseSqlServer("Server=localhost;Database=multilider_schema_design;Integrated Security=True;TrustServerCertificate=True")
            .Options);
}
