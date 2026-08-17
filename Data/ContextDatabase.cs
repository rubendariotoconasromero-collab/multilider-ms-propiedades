using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Data;

public class ContextDatabase(DbContextOptions<ContextDatabase> options) : DbContext(options)
{
    public DbSet<Ciudad>         Ciudades         { get; set; }
    public DbSet<Distrito>       Distritos        { get; set; }
    public DbSet<SectorUrbano>   SectoresUrbanos  { get; set; }
    public DbSet<Propietario>    Propietarios     { get; set; }
    public DbSet<Ubicacion>      Ubicaciones      { get; set; }
    public DbSet<Propiedad>      Propiedades      { get; set; }
    public DbSet<Caracteristica> Caracteristicas  { get; set; }
    public DbSet<ImagenPropiedad> ImagenesPropiedades { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Nombres de tabla en snake_case
        modelBuilder.Entity<Ciudad>().ToTable("ciudades");
        modelBuilder.Entity<Distrito>().ToTable("distritos");
        modelBuilder.Entity<SectorUrbano>().ToTable("sectores_urbanos");
        modelBuilder.Entity<Propietario>().ToTable("propietarios");
        modelBuilder.Entity<Ubicacion>().ToTable("ubicaciones");
        modelBuilder.Entity<Propiedad>().ToTable("propiedades");
        modelBuilder.Entity<Caracteristica>().ToTable("caracteristicas");
        modelBuilder.Entity<ImagenPropiedad>().ToTable("imagenes_propiedades");

        // Mapeo de columnas snake_case
        modelBuilder.Entity<Distrito>()
            .Property(d => d.CiudadId).HasColumnName("ciudad_id");

        modelBuilder.Entity<SectorUrbano>()
            .Property(s => s.DistritoId).HasColumnName("distrito_id");

        modelBuilder.Entity<Propietario>()
            .Property(p => p.LugarExpedicion).HasColumnName("lugar_expedicion");
        modelBuilder.Entity<Propietario>()
            .Property(p => p.NombreCompleto).HasColumnName("nombre_completo");
        modelBuilder.Entity<Propietario>()
            .Property(p => p.NombreEmpresa).HasColumnName("nombre_empresa");

        modelBuilder.Entity<Ubicacion>()
            .Property(u => u.UrlMaps).HasColumnName("url_maps");

        modelBuilder.Entity<Propiedad>()
            .Property(p => p.SectorUrbanoId).HasColumnName("sector_urbano_id");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.UbicacionId).HasColumnName("ubicacion_id");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.PrecioVenta).HasColumnName("precio_venta").HasColumnType("decimal(18,2)");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.SuperficieM2).HasColumnName("superficie_m2").HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.SuperficieConstruidaM2).HasColumnName("superficie_construida_m2").HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.FrenteMts).HasColumnName("frente_mts").HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.FondoMts).HasColumnName("fondo_mts").HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.EsEsquina).HasColumnName("es_esquina");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.NroLote).HasColumnName("nro_lote");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.ColindaNorte).HasColumnName("colinda_norte");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.ColindaSur).HasColumnName("colinda_sur");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.ColindaEste).HasColumnName("colinda_este");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.ColindaOeste).HasColumnName("colinda_oeste");
        modelBuilder.Entity<Propiedad>()
            .Property(p => p.EsDestacado).HasColumnName("es_destacado");

        modelBuilder.Entity<ImagenPropiedad>()
            .Property(i => i.PropiedadId).HasColumnName("propiedad_id");
        modelBuilder.Entity<ImagenPropiedad>()
            .Property(i => i.EsPrincipal).HasColumnName("es_principal");

        // created_at / updated_at en snake_case para todas las entidades
        foreach (var entity in new[]
        {
            typeof(Ciudad), typeof(Distrito), typeof(SectorUrbano), typeof(Propietario),
            typeof(Ubicacion), typeof(Propiedad), typeof(Caracteristica), typeof(ImagenPropiedad)
        })
        {
            modelBuilder.Entity(entity).Property("CreatedAt").HasColumnName("created_at");
            modelBuilder.Entity(entity).Property("UpdatedAt").HasColumnName("updated_at");
        }

        // Muchos-a-Muchos: Propiedad ↔ Propietario
        modelBuilder.Entity<Propiedad>()
            .HasMany(p => p.Propietarios)
            .WithMany(p => p.Propiedades)
            .UsingEntity<Dictionary<string, object>>(
                "propiedad_propietario",
                j => j.HasOne<Propietario>().WithMany().HasForeignKey("propietarios_id"),
                j => j.HasOne<Propiedad>().WithMany().HasForeignKey("propiedades_id"));

        // Muchos-a-Muchos: Propiedad ↔ Caracteristica
        modelBuilder.Entity<Propiedad>()
            .HasMany(p => p.Caracteristicas)
            .WithMany(c => c.Propiedades)
            .UsingEntity<Dictionary<string, object>>(
                "caracteristica_propiedad",
                j => j.HasOne<Caracteristica>().WithMany().HasForeignKey("caracteristicas_id"),
                j => j.HasOne<Propiedad>().WithMany().HasForeignKey("propiedades_id"));

        // 1-a-1: Propiedad → Ubicacion
        modelBuilder.Entity<Propiedad>()
            .HasOne(p => p.Ubicacion)
            .WithOne(u => u.Propiedad)
            .HasForeignKey<Propiedad>(p => p.UbicacionId);
    }
}
