using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MSMultilider.Propiedades.Models;
using MSMultilider.Propiedades.Services;
using Xunit;
using static MSMultilider.Propiedades.Tests.SqlCatalogTests;
namespace MSMultilider.Propiedades.Tests;
public sealed class CatalogIntegrityTests {
    [SqlCatalogFact]public async Task HeadReadsKeepAuthorizationAndVersionHeaders() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        using var response=await c.SendAsync(new HttpRequestMessage(HttpMethod.Head,"/api/propiedades/1"));Assert.Equal(HttpStatusCode.OK,response.StatusCode);Assert.NotNull(response.Headers.ETag);
        c.DefaultRequestHeaders.Authorization=null;Assert.Equal(HttpStatusCode.Unauthorized,(await c.SendAsync(new HttpRequestMessage(HttpMethod.Head,"/api/propiedades/1"))).StatusCode);
    }
    [SqlCatalogFact]public async Task ReferenceCrudNullableOwnerAndLocationRemainCompatible() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        var city=(await Body(await Send(c,"POST","/api/ciudades",new{nombre="Santa Cruz á",departamento="Fixture"}),201)).GetProperty("data").GetProperty("id").GetInt32();
        var district=(await Body(await Send(c,"POST","/api/distritos",new{nombre="Distrito",ciudad_id=city}),201)).GetProperty("data").GetProperty("id").GetInt32();
        var sector=(await Body(await Send(c,"POST","/api/sectores-urbanos",new{nombre="Urbanización",distrito_id=district,tipo="Barrio",uv="9",manzano="2"}),201)).GetProperty("data").GetProperty("id").GetInt32();
        var company=new{tipo="empresa",nombre_completo="Representante",nombre_empresa="Empresa ficticia",ci=(string?)null};
        var owner=(await Body(await Send(c,"POST","/api/propietarios",company),201)).GetProperty("data").GetProperty("id").GetInt32();await Body(await Send(c,"POST","/api/propietarios",company),201);
        var feature=(await Body(await Send(c,"POST","/api/caracteristicas",new{nombre="Electricidad",tipo="Servicio"}),201)).GetProperty("data").GetProperty("id").GetInt32();
        var payload=Property();payload["propietario_ids"]=new[]{owner};payload["sector_urbano_id"]=sector;payload["caracteristicas"]=new[]{feature};payload["ubicacion"]=new{referencia="Initial",latitud=-17.3,longitud=-63.2};payload["direccion"]="Preserve optional field";
        var created=(await Body(await Send(c,"POST","/api/propiedades",payload),201)).GetProperty("data");var id=created.GetProperty("id").GetInt32();var location=created.GetProperty("ubicacion_id").GetInt32();
        payload.Remove("ubicacion");payload.Remove("direccion");payload.Remove("caracteristicas");
        var edited=(await Body(await Send(c,"PUT",$"/api/propiedades/{id}",payload,version:created.GetProperty("version").GetString()))).GetProperty("data");Assert.Equal("Preserve optional field",edited.GetProperty("direccion").GetString());Assert.Equal(location,edited.GetProperty("ubicacion_id").GetInt32());Assert.Single(edited.GetProperty("caracteristicas").EnumerateArray());
        await Body(await Send(c,"POST",$"/api/propiedades/{id}/caracteristicas/sync",new{caracteristica_ids=Array.Empty<int>()}));
        await Body(await Send(c,"PUT",$"/api/ubicaciones/{location}",new{referencia="Updated only"}));var u=await Body(await c.GetAsync($"/api/ubicaciones/{location}"));Assert.Equal(-17.3,u.GetProperty("latitud").GetDouble());
        await Body(await Send(c,"DELETE",$"/api/ubicaciones/{location}"));var detail=await Body(await c.GetAsync($"/api/propiedades/{id}"));Assert.Equal(JsonValueKind.Null,detail.GetProperty("ubicacion_id").ValueKind);
        var key=Guid.NewGuid();await Body(await Send(c,"DELETE",$"/api/ciudades/{city}",key:key));await Body(await Send(c,"DELETE",$"/api/ciudades/{city}",key:key));var inactive=await Body(await c.GetAsync($"/api/ciudades/{city}"));Assert.False(inactive.GetProperty("estado").GetBoolean());
        await Body(await Send(c,"PUT",$"/api/ciudades/{city}",new{nombre="Renamed",departamento="Fixture"}));Assert.False((await Body(await c.GetAsync($"/api/ciudades/{city}"))).GetProperty("estado").GetBoolean());
    }
    [SqlCatalogFact]public async Task ConcurrentCodesAndPrincipalChangesAreUniqueAndFailedSqlDoesNotPublishFiles() {
        await using var f=new SqlCatalogFactory();using var a=await f.Client();using var b=await f.Client();
        var creates=await Task.WhenAll(Send(a,"POST","/api/propiedades",Property()),Send(b,"POST","/api/propiedades",Property()));var first=(await Body(creates[0],201)).GetProperty("data");var second=(await Body(creates[1],201)).GetProperty("data");Assert.NotEqual(first.GetProperty("codigo").GetString(),second.GetProperty("codigo").GetString());
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=");
        async Task<HttpResponseMessage> Upload(){using var form=new MultipartFormDataContent();form.Add(new ByteArrayContent(png),"imagenes[]","fixture.png");return await a.PostAsync("/api/propiedades/1/imagenes",form);}
        var one=(await Body(await Upload())).GetProperty("data")[0].GetProperty("id").GetInt32();var two=(await Body(await Upload())).GetProperty("data")[0].GetProperty("id").GetInt32();
        var principals=await Task.WhenAll(Send(a,"PATCH",$"/api/propiedades/imagenes/{one}/principal"),Send(b,"PATCH",$"/api/propiedades/imagenes/{two}/principal"));foreach(var response in principals)await Body(response);
        await f.WithDb(async db=>{Assert.Equal(1,await db.ImagenesPropiedades.CountAsync(x=>x.EsPrincipal));await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER F4_reject_media ON imagenes_propiedades AFTER INSERT AS THROW 51000,'fixture rejection',1");});
        await Body(await Upload(),409);
        await f.WithDb(async db=>{Assert.Equal(2,await db.ImagenesPropiedades.CountAsync());Assert.Equal(2,Directory.GetFiles(Path.Combine(f.Storage,"objects")).Length);});
    }
    [SqlCatalogFact]public async Task AllFormatsAndFileBatchLimitsAreEnforcedBeforePublication() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();
        var formats=new (string Ext,string Base64)[]{("jpg","/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAABAAEDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD3+iiigD//2Q=="),("gif","R0lGODdhAQABAIEAAP///wAAAAAAAAAAACwAAAAAAQABAAAIBAABBAQAOw=="),("png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4//8/AAX+Av4N70a4AAAAAElFTkSuQmCC")};
        async Task<HttpResponseMessage> Upload(params (string Name,byte[] Bytes)[] files){using var form=new MultipartFormDataContent();foreach(var file in files)form.Add(new ByteArrayContent(file.Bytes),"imagenes[]",file.Name);return await c.PostAsync("/api/propiedades/1/imagenes",form);}
        foreach(var image in formats)await Body(await Upload(("fixture."+image.Ext,Convert.FromBase64String(image.Base64))));
        var gif=Convert.FromBase64String(formats[1].Base64);var max=new byte[2048*1024];gif.CopyTo(max,0);
        await Body(await Upload(("fixture.gif",max)));
        await Body(await Upload(("fixture.gif",new byte[2048*1024+1])),413);
        await Body(await Upload(Enumerable.Range(0,11).Select(x=>("fixture.gif",gif)).ToArray()),422);
        await Body(await Upload(Enumerable.Range(0,10).Select(x=>("fixture.gif",max)).ToArray()));
        await f.WithDb(async db=>{Assert.Equal(14,await db.ImagenesPropiedades.CountAsync());Assert.Equal(1,await db.ImagenesPropiedades.CountAsync(x=>x.EsPrincipal));});
    }
    [SqlCatalogFact]public async Task LegacyImagesImportByManifestChecksumAndReplayWithoutDuplication() {
        await using var f=new SqlCatalogFactory();using var c=await f.Client();var legacy=Path.Combine(f.Storage,"legacy");Directory.CreateDirectory(legacy);
        var bytes=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=");await File.WriteAllBytesAsync(Path.Combine(legacy,"photo.png"),bytes);var checksum=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));var manifest=Path.Combine(f.Storage,"legacy-manifest.json");
        await f.WithDb(async db=>{
            var row=new ImagenPropiedad{PropiedadId=1,Url="/uploads/old.png",EsPrincipal=true};db.ImagenesPropiedades.Add(row);await db.SaveChangesAsync();
            await File.WriteAllTextAsync(manifest,JsonSerializer.Serialize(new{database=f.DatabaseName,images=new[]{new{id=row.Id,path="photo.png",sha256=checksum}}}));
            var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Catalog:LegacyRoot",legacy},{"Catalog:LegacyManifest",manifest},{"Catalog:StorageRoot",f.Storage}}).Build();
            var media=new CatalogMedia(config,f.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>());var importer=new LegacyMediaImport(db,media,config);Assert.Equal(1,await importer.Run());Assert.Equal(0,await importer.Run());Assert.Single(Directory.GetFiles(Path.Combine(f.Storage,"objects")));Assert.Equal(checksum,row.ContentHash);
            await File.WriteAllTextAsync(manifest,JsonSerializer.Serialize(new{database="another_database",images=new[]{new{id=row.Id,path="photo.png",sha256=checksum}}}));await Assert.ThrowsAsync<InvalidOperationException>(()=>importer.Run());
        });
        Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync("/uploads/old.png")).StatusCode);
    }
}
