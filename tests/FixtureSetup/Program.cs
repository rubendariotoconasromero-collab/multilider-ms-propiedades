using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Models;
if(Environment.GetEnvironmentVariable("MULTILIDER_TEST_ISOLATED")!="1") throw new InvalidOperationException("Isolated runner required.");
var builder=new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("MULTILIDER_PROPERTIES_TEST_CONNECTION"));
const string prefix="multilider_properties_f3_test_";
if(builder.DataSource!="localhost" || !builder.InitialCatalog.StartsWith(prefix,StringComparison.Ordinal) ||
    !Guid.TryParseExact(builder.InitialCatalog[prefix.Length..],"N",out _)) throw new InvalidOperationException("Unsafe test database.");
await using var db=new ContextDatabase(new DbContextOptionsBuilder<ContextDatabase>().UseSqlServer(builder.ConnectionString).Options);
if(args.Contains("drop")) {await db.Database.EnsureDeletedAsync();Console.WriteLine("Temporary properties database removed.");return;}
var creator=db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
if(!await creator.ExistsAsync())await creator.CreateAsync();
await CatalogMigrations.Apply(db);
if(args.Contains("schema-only")){Console.WriteLine("Isolated catalog schema prepared.");return;}
if(args.Contains("import")){await Multilider.Fixtures.SyntheticCatalogImporter.Run(db,Environment.GetEnvironmentVariable("Catalog__StorageRoot")??throw new InvalidOperationException("Fixture storage required."));Console.WriteLine("Synthetic catalogue import verified.");return;}
#pragma warning disable EF1002 // Fixed table-name allowlist in this isolated fixture only.
foreach(var table in new[]{"ciudades","distritos","sectores_urbanos","propietarios","propiedades","caracteristicas"})await db.Database.ExecuteSqlRawAsync($"DBCC CHECKIDENT ('{table}',RESEED,77) WITH NO_INFOMSGS");
db.Caracteristicas.Add(new Caracteristica{Nombre="Agua fixture",Tipo="Servicio"});

#pragma warning restore EF1002
var city=new Ciudad {Nombre="Ciudad ficticia",Departamento="Prueba"};
var district=new Distrito {Ciudad=city,Nombre="Distrito ficticio"};
var sector=new SectorUrbano {Distrito=district,Nombre="Sector ficticio",Tipo="Barrio"};
var owner=new Propietario {NombreCompleto="Propietario ficticio",Ci="F3-TEST"};
db.Propiedades.Add(new Propiedad {Codigo="REMOTE-ONLY",Tipo="Lote",PrecioVenta=20000,Moneda="BOB",SuperficieM2=200,
    Estado="Disponible",SectorUrbano=sector,Propietarios=[owner]});
await db.SaveChangesAsync();
Console.WriteLine("Unique temporary SQL Server properties fixture prepared.");
