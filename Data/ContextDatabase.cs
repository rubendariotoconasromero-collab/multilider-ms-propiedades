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

    public DbSet<CatalogMutex> CatalogMutex => Set<CatalogMutex>();
    public DbSet<CatalogCommand> CatalogCommands => Set<CatalogCommand>();
    public DbSet<CatalogReservation> CatalogReservations => Set<CatalogReservation>();
    public DbSet<MediaCleanup> MediaCleanups => Set<MediaCleanup>();

    public async Task LockCatalog(CancellationToken ct = default)
    {
        if (Database.IsSqlServer())
            await Database.ExecuteSqlRawAsync("SELECT id FROM catalog_mutex WITH (UPDLOCK,HOLDLOCK) WHERE id=1", ct);
    }
    public async Task<Propiedad?> LockProperty(int id, CancellationToken ct = default)
    {
        if (Database.IsSqlServer())
            return await Propiedades.FromSqlInterpolated($"SELECT * FROM propiedades WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").SingleOrDefaultAsync(ct);
        return await Propiedades.FindAsync([id], ct);
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (!Database.IsSqlServer())
            foreach (var entry in ChangeTracker.Entries<Propiedad>().Where(x => x.State is EntityState.Modified or EntityState.Added))
                entry.Entity.Version = System.Security.Cryptography.RandomNumberGenerator.GetBytes(8);
        return base.SaveChangesAsync(ct);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CatalogMutex>().ToTable("catalog_mutex");
        modelBuilder.Entity<CatalogMutex>().Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        modelBuilder.Entity<CatalogMutex>().HasData(new CatalogMutex { Id=1, Codigo=0 });
        modelBuilder.Entity<CatalogCommand>().ToTable("catalog_commands");
        modelBuilder.Entity<CatalogCommand>().HasKey(x => x.Key);
        modelBuilder.Entity<CatalogCommand>().Property(x => x.Key).HasMaxLength(64);
        modelBuilder.Entity<CatalogCommand>().Property(x => x.Owner).HasMaxLength(64);
        modelBuilder.Entity<CatalogCommand>().Property(x => x.RequiredPermission).HasMaxLength(64);
        modelBuilder.Entity<CatalogCommand>().Property(x => x.RequestHash).HasMaxLength(64);
        modelBuilder.Entity<CatalogCommand>().HasIndex(x => new { x.Owner, x.CommandId }).IsUnique();
        modelBuilder.Entity<CatalogReservation>().ToTable("catalog_reservas", t => {
            t.HasCheckConstraint("CK_reserva_estado", "([Estado] IN ('Retenida','Confirmada') AND [Vigente]=1) OR ([Estado] IN ('Liberada','Vencida') AND [Vigente]=0)");
            t.HasCheckConstraint("CK_reserva_snapshot", "[FencingToken]>0 AND [PrecioVenta]>=0 AND [Moneda] IN ('BOB','USD') AND [Origin]='comercial'");
        });
        modelBuilder.Entity<CatalogReservation>().Property(x => x.Origin).HasMaxLength(32);
        modelBuilder.Entity<CatalogReservation>().Property(x => x.ActorIssuer).HasMaxLength(255);
        modelBuilder.Entity<CatalogReservation>().Property(x => x.ActorSubject).HasMaxLength(191);
        modelBuilder.Entity<CatalogReservation>().Property(x => x.Estado).HasMaxLength(20);
        modelBuilder.Entity<CatalogReservation>().Property(x => x.Moneda).HasMaxLength(3);
        modelBuilder.Entity<CatalogReservation>().Property(x => x.PriceVersion).HasMaxLength(64);
        modelBuilder.Entity<CatalogReservation>().Property(x => x.PrecioVenta).HasPrecision(18,2);
        modelBuilder.Entity<CatalogReservation>().HasIndex(x => new { x.Origin, x.OperationId }).IsUnique();
        modelBuilder.Entity<CatalogReservation>().HasIndex(x => x.PropiedadId).IsUnique().HasFilter("[Vigente] = 1");
        modelBuilder.Entity<CatalogReservation>().HasIndex(x => new { x.Estado, x.ExpiresAt });
        modelBuilder.Entity<CatalogReservation>().HasOne(x => x.Propiedad).WithMany().HasForeignKey(x => x.PropiedadId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MediaCleanup>().ToTable("catalog_media_cleanup");
        modelBuilder.Entity<MediaCleanup>().Property(x => x.StorageKey).HasMaxLength(500);
        modelBuilder.Entity<Propiedad>().Property(x => x.Codigo).HasMaxLength(100);
        modelBuilder.Entity<Propiedad>().HasIndex(x => x.Codigo).IsUnique().HasFilter("[Codigo] IS NOT NULL");
        if (Database.IsSqlServer()) modelBuilder.Entity<Propiedad>().Property(x => x.Version).IsRowVersion();
        else modelBuilder.Entity<Propiedad>().Property(x => x.Version).IsConcurrencyToken().ValueGeneratedNever();
        modelBuilder.Entity<Propietario>().Property(x => x.Ci).HasMaxLength(50);
        modelBuilder.Entity<Propietario>().HasIndex(x => x.Ci).IsUnique().HasFilter("[Ci] IS NOT NULL");
        modelBuilder.Entity<Caracteristica>().Property(x => x.Nombre).HasMaxLength(255);
        modelBuilder.Entity<Caracteristica>().HasIndex(x => x.Nombre).IsUnique();
        modelBuilder.Entity<ImagenPropiedad>().Property(x => x.StorageKey).HasMaxLength(500);
        modelBuilder.Entity<ImagenPropiedad>().Property(x => x.ContentHash).HasMaxLength(64);
        modelBuilder.Entity<ImagenPropiedad>().Property(x => x.ContentType).HasMaxLength(50);
        modelBuilder.Entity<ImagenPropiedad>().HasIndex(x => x.PublicId).IsUnique();
        modelBuilder.Entity<ImagenPropiedad>().HasIndex(x => x.PropiedadId).IsUnique().HasFilter("[es_principal] = 1");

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
            .HasForeignKey<Propiedad>(p => p.UbicacionId).OnDelete(DeleteBehavior.SetNull);
    }
}
