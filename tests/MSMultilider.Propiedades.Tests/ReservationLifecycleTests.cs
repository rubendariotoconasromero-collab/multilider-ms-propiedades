using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MSMultilider.Propiedades.Services;
using Xunit;
using static MSMultilider.Propiedades.Tests.SqlCatalogTests;
namespace MSMultilider.Propiedades.Tests;
public sealed class ReservationLifecycleTests {
    [SqlCatalogFact]public async Task ExpiryReplayAndFenceCannotTouchAnotherGeneration() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        var p=await Body(await c.GetAsync("/api/propiedades/1"));var a=new ReserveRequest(Guid.NewGuid(),Guid.NewGuid(),p.GetProperty("version").GetString()!);
        var first=await Body(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",a));
        var expires=first.GetProperty("expires_at_utc").GetDateTime();
        var replay=await Body(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",a));Assert.Equal(expires,replay.GetProperty("expires_at_utc").GetDateTime());
        f.Clock.Now=f.Clock.Now.AddMinutes(16);
        replay=await Body(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",a));Assert.Equal("Vencida",replay.GetProperty("estado_reserva").GetString());
        p=await Body(await c.GetAsync("/api/propiedades/1"));var b=new ReserveRequest(Guid.NewGuid(),Guid.NewGuid(),p.GetProperty("version").GetString()!);
        var second=await Body(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",b));Assert.True(second.GetProperty("fencing_token").GetInt64()>first.GetProperty("fencing_token").GetInt64());
        var stale=new ReservationRequest(a.OperacionId,Guid.NewGuid(),first.GetProperty("fencing_token").GetInt64());
        await Body(await Send(c,"POST","/internal/catalogo/v1/reservas/"+first.GetProperty("reserva_id").GetString()+"/liberar",stale),409);
        await f.WithDb(async db=>{Assert.Single(await db.CatalogReservations.Where(x=>x.Vigente).ToListAsync());Assert.Equal("Reservado",(await db.Propiedades.FindAsync(1))!.Estado);});
    }
    [SqlCatalogFact]public async Task ConfirmedNeverExpiresAndPriceIsFrozenButDescriptionMayChange() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        var p=await Body(await c.GetAsync("/api/propiedades/1"));var op=Guid.NewGuid();var cmd=Guid.NewGuid();
        var r=await Body(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",new ReserveRequest(op,cmd,p.GetProperty("version").GetString()!,10000,"BOB")));
        var payload=Property();payload["precio_venta"]=999m;payload["estado"]="Reservado";
        await Body(await Send(c,"PUT","/api/propiedades/1",payload,version:r.GetProperty("version").GetString()),409);
        payload["precio_venta"]=10000m;payload["direccion"]="Updated description";
        await Body(await Send(c,"PUT","/api/propiedades/1",payload,version:r.GetProperty("version").GetString()));
        var change=new ReservationRequest(op,Guid.NewGuid(),r.GetProperty("fencing_token").GetInt64(),r.GetProperty("price_version").GetString());
        var path="/internal/catalogo/v1/reservas/"+r.GetProperty("reserva_id").GetString();
        await Body(await Send(c,"POST",path+"/confirmar",change));f.Clock.Now=f.Clock.Now.AddDays(1);
        var current=await Body(await c.GetAsync($"/internal/catalogo/v1/operaciones/{op}/reserva"));Assert.Equal("Confirmada",current.GetProperty("estado_reserva").GetString());Assert.Equal("Vendido",current.GetProperty("estado_propiedad").GetString());
        await Body(await Send(c,"POST",path+"/liberar",change with{CommandId=Guid.NewGuid()}),409);
        var receipt=await Body(await c.GetAsync($"/internal/catalogo/v1/comandos/{cmd}"));Assert.Equal("Confirmada",receipt.GetProperty("estado_actual").GetProperty("estado_reserva").GetString());
    }
    [SqlCatalogFact]public async Task UserTokenAloneAndCertificateAloneCannotReserve() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        var p=await Body(await c.GetAsync("/api/propiedades/1"));var body=new ReserveRequest(Guid.NewGuid(),Guid.NewGuid(),p.GetProperty("version").GetString()!);
        c.DefaultRequestHeaders.Remove("X-Test-Certificate");await Body(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",body),403);
        c.DefaultRequestHeaders.Add("X-Test-Certificate","valid");c.DefaultRequestHeaders.Authorization=null;Assert.Equal(HttpStatusCode.Unauthorized,(await Send(c,"POST","/internal/catalogo/v1/propiedades/1/reservas",body)).StatusCode);
        using var denied=await f.Client(permissions:["acceso_propiedades"]);Assert.Equal(HttpStatusCode.Forbidden,(await Send(denied,"POST","/internal/catalogo/v1/propiedades/1/reservas",body)).StatusCode);
    }
    [SqlCatalogFact]public async Task RenewConfirmAndExpiryRacesHaveOneCoherentTerminalState() {
        foreach(var atExpiry in new[]{false,true}) {
            await using var f=new SqlCatalogFactory();using var a=await f.Client();using var b=await f.Client();
            var p=await Body(await a.GetAsync("/api/propiedades/1"));var operation=Guid.NewGuid();
            var reserve=await Body(await Send(a,"POST","/internal/catalogo/v1/propiedades/1/reservas",new ReserveRequest(operation,Guid.NewGuid(),p.GetProperty("version").GetString()!)));
            var expiry=reserve.GetProperty("expires_at_utc").GetDateTime();f.Clock.Now=new DateTimeOffset(expiry,TimeSpan.Zero).AddMilliseconds(atExpiry?0:-1);
            var path="/internal/catalogo/v1/reservas/"+reserve.GetProperty("reserva_id").GetString();
            var command=new ReservationRequest(operation,Guid.NewGuid(),reserve.GetProperty("fencing_token").GetInt64(),reserve.GetProperty("price_version").GetString());
            var results=await Task.WhenAll(Send(a,"POST",path+"/renovar",command),Send(b,"POST",path+"/confirmar",command with{CommandId=Guid.NewGuid()}));
            if(atExpiry)Assert.All(results,x=>Assert.Equal(HttpStatusCode.Conflict,x.StatusCode));
            else {Assert.Equal(HttpStatusCode.OK,results[1].StatusCode);Assert.Contains(results[0].StatusCode,new[]{HttpStatusCode.OK,HttpStatusCode.Conflict});}
            f.Clock.Now=f.Clock.Now.AddDays(1);var current=await Body(await a.GetAsync($"/internal/catalogo/v1/operaciones/{operation}/reserva"));
            Assert.Equal(atExpiry?"Vencida":"Confirmada",current.GetProperty("estado_reserva").GetString());Assert.Equal(atExpiry?"Disponible":"Vendido",current.GetProperty("estado_propiedad").GetString());
        }
    }
    [SqlCatalogFact]public async Task BaselineWithoutHistoryAdoptsOnlyExactSchemaAndPreservesCodes() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        await f.WithDb(async db=>{
            var first=db.Database.GetMigrations().First();await db.GetService<IMigrator>().MigrateAsync(first);
            await db.Database.ExecuteSqlRawAsync("DROP TABLE __EFMigrationsHistory");
            db.ChangeTracker.Clear();await Data.CatalogMigrations.Apply(db);
            Assert.Equal("LEGACY-F4",(await db.Propiedades.SingleAsync()).Codigo);Assert.Equal(3,(await db.Database.GetAppliedMigrationsAsync()).Count());
        });
    }
    [SqlCatalogFact]public async Task SameNamedWrongIndexStopsBeforeAdoptingOrChangingData() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        await f.WithDb(async db=>{
            await db.GetService<IMigrator>().MigrateAsync(db.Database.GetMigrations().First());await db.Database.ExecuteSqlRawAsync("DROP TABLE __EFMigrationsHistory");
            await db.Database.ExecuteSqlRawAsync("DROP INDEX IX_distritos_ciudad_id ON distritos; CREATE INDEX IX_distritos_ciudad_id ON distritos(Id)");
            await Assert.ThrowsAsync<InvalidOperationException>(()=>Data.CatalogMigrations.Apply(db));
            var connection=db.Database.GetDbConnection();await using var command=connection.CreateCommand();command.CommandText="SELECT COUNT(*) FROM sys.tables WHERE name='__EFMigrationsHistory'";Assert.Equal(0,Convert.ToInt32(await command.ExecuteScalarAsync()));
        });
    }
    [SqlCatalogFact]public async Task MediaPublicationReplayAndDeletionAreMetadataControlled() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=");
        async Task<HttpResponseMessage> Upload(Guid id,byte[] bytes){using var form=new MultipartFormDataContent();var content=new ByteArrayContent(bytes);content.Headers.ContentType=new("image/png");form.Add(content,"imagenes[]","fixture.png");var request=new HttpRequestMessage(HttpMethod.Post,"/api/propiedades/1/imagenes"){Content=form};request.Headers.Add("Idempotency-Key",id.ToString());return await c.SendAsync(request);}
        var key=Guid.NewGuid();var first=await Body(await Upload(key,png));await Body(await Upload(key,png));
        var image=first.GetProperty("data")[0];var url=image.GetProperty("url").GetString()!;Assert.Equal(HttpStatusCode.OK,(await c.GetAsync(url)).StatusCode);
        await f.WithDb(async db=>{Assert.Equal(1,await db.ImagenesPropiedades.CountAsync());var row=await db.ImagenesPropiedades.SingleAsync();row.Publicada=false;await db.SaveChangesAsync();});
        Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync(url)).StatusCode);Assert.Equal(HttpStatusCode.OK,(await c.GetAsync("/api/catalogo/imagenes/"+image.GetProperty("id").GetInt32()+"/contenido")).StatusCode);
        await Body(await Upload(Guid.NewGuid(),new byte[]{1,2,3,4,5,6,7,8}),422);
        await Body(await Send(c,"DELETE","/api/propiedades/imagenes/"+image.GetProperty("id").GetInt32()));
        await f.WithDb(async db=>{Assert.Equal(1,await db.MediaCleanups.CountAsync());await new CatalogMedia(new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Catalog:StorageRoot",f.Storage}}).Build(),f.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>()).Cleanup(db);Assert.Empty(Directory.GetFiles(Path.Combine(f.Storage,"objects")));});
    }
}
