using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Models;
using Xunit;
namespace MSMultilider.Propiedades.Tests;
public sealed class ImportTests {
    [SqlCatalogFact]public async Task ExplicitSyntheticMappingsPreserveEveryRelationAndCanBeReplayed() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        await f.WithDb(async db=>{
            var before=await db.Propiedades.CountAsync();var first=await Multilider.Fixtures.SyntheticCatalogImporter.Run(db,f.Storage);var second=await Multilider.Fixtures.SyntheticCatalogImporter.Run(db,f.Storage);
            Assert.Equal(first,second);Assert.NotEqual(1,first["propiedad"]);Assert.NotEqual(1,first["propietario"]);Assert.Equal(before+1,await db.Propiedades.CountAsync());Assert.Equal(8,await db.CatalogCommands.CountAsync(x=>x.Owner=="synthetic-f4-v1"));
            var p=await db.Propiedades.Include(x=>x.Propietarios).Include(x=>x.Caracteristicas).SingleAsync(x=>x.Id==first["propiedad"]);Assert.Equal("IMPORT-F4",p.Codigo);Assert.Equal(first["sector"],p.SectorUrbanoId);Assert.Equal(first["propietario"],p.Propietarios.Single().Id);
        });
    }
}
