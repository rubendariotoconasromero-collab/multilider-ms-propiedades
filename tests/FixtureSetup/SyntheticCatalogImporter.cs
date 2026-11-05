using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Models;
namespace Multilider.Fixtures;
// Deliberately fixed synthetic data. This utility cannot import a business database or user file.
public static class SyntheticCatalogImporter {
    private const string Dataset="synthetic-f4-v1";
    public static async Task<Dictionary<string,int>> Run(ContextDatabase db,string storage) {
        var connection=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        var prefixes=new[]{"multilider_catalog_f4_test_","multilider_properties_f3_test_"};
        if(connection.DataSource!="localhost"||!prefixes.Any(prefix=>connection.InitialCatalog.StartsWith(prefix,StringComparison.Ordinal)&&Guid.TryParseExact(connection.InitialCatalog[prefix.Length..],"N",out _)))throw new InvalidOperationException("Only newly generated fixture databases are accepted.");
        if(Environment.GetEnvironmentVariable("MULTILIDER_TEST_ISOLATED")!="1"&&Environment.GetEnvironmentVariable("MULTILIDER_SQLSERVER_TESTS")!="1")throw new InvalidOperationException("Isolated fixture runner required.");
        var root=Path.GetFullPath(storage);
        var tempRoot=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"multilider-catalog-f4-tests"))+Path.DirectorySeparatorChar;
        var integrationRoot=Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(),"..","backend","storage","framework","testing","catalog-media-f4"));
        if(!(root.StartsWith(tempRoot,StringComparison.OrdinalIgnoreCase)&&Guid.TryParseExact(Path.GetFileName(root),"N",out _))&&!root.Equals(integrationRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Fixture storage is outside its sandbox.");
        Directory.CreateDirectory(Path.Combine(root,"objects"));
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=");var checksum=Convert.ToHexString(SHA256.HashData(png));
        var ids=new Dictionary<string,int>();await using var tx=await db.Database.BeginTransactionAsync();await db.LockCatalog();
        async Task<int> Map<T>(string entity,Func<Task<T>> create,Func<T,int> id) where T:class {
            var key=CatalogProtocol.Hash(Dataset+"|"+entity+"|1");var receipt=await db.CatalogCommands.FindAsync(key);
            if(receipt is not null) {var target=JsonSerializer.Deserialize<Dictionary<string,int>>(receipt.Result)!["target_id"];if(await db.Set<T>().FindAsync(target) is null)throw new InvalidDataException("Mapped row missing; reconcile fixture.");ids[entity]=target;return target;}
            var row=await create();db.Set<T>().Add(row);await db.SaveChangesAsync();var targetId=id(row);
            db.CatalogCommands.Add(new(){Key=key,Owner=Dataset,CommandId=Guid.NewGuid(),RequestHash=CatalogProtocol.Hash(entity+"|source-id:1|"+checksum),Result=JsonSerializer.Serialize(new{source_id=1,target_id=targetId}),RequiredPermission="fixture-import",Status=201});await db.SaveChangesAsync();ids[entity]=targetId;return targetId;
        }
        await Map("ciudad",()=>Task.FromResult(new Ciudad{Nombre="Importación sintética",Departamento="Prueba"}),x=>x.Id);
        await Map("distrito",()=>Task.FromResult(new Distrito{CiudadId=ids["ciudad"],Nombre="Distrito importado"}),x=>x.Id);
        await Map("sector",()=>Task.FromResult(new SectorUrbano{DistritoId=ids["distrito"],Nombre="Sector importado",Tipo="Barrio"}),x=>x.Id);
        await Map("propietario",()=>Task.FromResult(new Propietario{Tipo="persona_natural",NombreCompleto="Persona sintética",Ci="IMPORT-F4-CI",Correo="fixture@example.test"}),x=>x.Id);
        await Map("ubicacion",()=>Task.FromResult(new Ubicacion{Referencia="Solo fixture",Latitud=-17.3,Longitud=-63.2}),x=>x.Id);
        await Map("caracteristica",()=>Task.FromResult(new Caracteristica{Nombre="Característica importada",Tipo="Servicio"}),x=>x.Id);
        await Map("propiedad",async()=>new Propiedad{Codigo="IMPORT-F4",SectorUrbanoId=ids["sector"],UbicacionId=ids["ubicacion"],Tipo="Lote",PrecioVenta=12345.67m,SuperficieM2=230.5m,Moneda="USD",Estado="Disponible",Propietarios=[(await db.Propietarios.FindAsync(ids["propietario"]))!],Caracteristicas=[(await db.Caracteristicas.FindAsync(ids["caracteristica"]))!]},x=>x.Id);
        await Map("imagen",async()=>{var publicId=Guid.NewGuid();var key="objects/"+publicId.ToString("N")+".png";await File.WriteAllBytesAsync(Path.Combine(root,key),png);return new ImagenPropiedad{PropiedadId=ids["propiedad"],PublicId=publicId,StorageKey=key,ContentHash=checksum,ContentType="image/png",Size=png.Length,EsPrincipal=true,Url=$"/api/public/catalogo/imagenes/{publicId:D}/{checksum}"};},x=>x.Id);
        var property=await db.Propiedades.Include(x=>x.Propietarios).Include(x=>x.Caracteristicas).SingleAsync(x=>x.Id==ids["propiedad"]);
        if(property.SectorUrbanoId!=ids["sector"]||property.UbicacionId!=ids["ubicacion"]||property.Propietarios.Single().Id!=ids["propietario"]||property.Caracteristicas.Single().Id!=ids["caracteristica"]||property.PrecioVenta!=12345.67m)throw new InvalidDataException("Fixture mapping drift.");
        var image=await db.ImagenesPropiedades.SingleAsync(x=>x.Id==ids["imagen"]);var path=Path.Combine(root,image.StorageKey!);if(!Path.GetFullPath(path).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path)))!=checksum)throw new InvalidDataException("Fixture file drift.");
        await tx.CommitAsync();await File.WriteAllTextAsync(Path.Combine(root,"synthetic-f4-manifest.json"),JsonSerializer.Serialize(new{dataset=Dataset,source="synthetic-only",ids,sha256=checksum},new JsonSerializerOptions{WriteIndented=true}));return ids;
    }
}
