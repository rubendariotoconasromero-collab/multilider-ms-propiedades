using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Models;
using MSMultilider.Propiedades.Services;
using Xunit;

namespace MSMultilider.Propiedades.Tests;

public sealed class SqlCatalogTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    internal static async Task<JsonElement> Body(HttpResponseMessage response, int status = 200)
    { Assert.Equal(status, (int)response.StatusCode); return await response.Content.ReadFromJsonAsync<JsonElement>(); }
    internal static Task<HttpResponseMessage> Send(HttpClient client, string method, string path, object? body = null, Guid? key = null, string? version = null)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (key.HasValue) request.Headers.Add("Idempotency-Key", key.Value.ToString());
        if (version is not null) request.Headers.TryAddWithoutValidation("If-Match", "\"" + version + "\"");
        return client.SendAsync(request);
    }
    internal static Dictionary<string, object?> Property() => new() { ["propietario_ids"] = new[] { 1 }, ["sector_urbano_id"] = 1,
        ["tipo"] = "Lote", ["precio_venta"] = 25000.25m, ["moneda"] = "BOB", ["superficie_m2"] = 200m,
        ["estado"] = "Disponible", ["activo"] = true, ["caracteristicas"] = new[] { 1 } };

    [SqlCatalogFact] public async Task MigrationCrudAggregateAndReplayPreserveData()
    {
        await using var factory = new SqlCatalogFactory(); using var client = await factory.Client();
        await factory.WithDb(async db => { Assert.Equal(3, (await db.Database.GetAppliedMigrationsAsync()).Count()); await Data.CatalogMigrations.Apply(db); Assert.Equal(1, await db.Propiedades.CountAsync()); });
        var payload = Property(); payload["ubicacion"] = new { referencia = "Fixture", url_maps = "https://www.google.com/maps", latitud = -17.3, longitud = -63.2 };
        var key = Guid.NewGuid(); var first = await Body(await Send(client, "POST", "/api/propiedades", payload, key), 201);
        var second = await Body(await Send(client, "POST", "/api/propiedades", payload, key), 201);
        Assert.Equal(first.GetProperty("data").GetProperty("id").GetInt32(), second.GetProperty("data").GetProperty("id").GetInt32());
        await factory.WithDb(async db => { Assert.Equal(2, await db.Propiedades.CountAsync()); Assert.Equal(1, await db.Ubicaciones.CountAsync()); });
        payload["precio_venta"] = 99;
        Assert.Equal(HttpStatusCode.Conflict, (await Send(client, "POST", "/api/propiedades", payload, key)).StatusCode);
    }
    [SqlCatalogFact] public async Task InvalidRelationsAndCompanyDoNotWritePartially()
    {
        await using var factory = new SqlCatalogFactory(); using var client = await factory.Client();
        var payload = Property(); payload["propietario_ids"] = new[] { 999 }; payload["ubicacion"] = new { referencia = "Must roll back" };
        await Body(await Send(client, "POST", "/api/propiedades", payload), 422);
        await Body(await Send(client, "POST", "/api/propietarios", new { tipo = "empresa", nombre_completo = "Empresa", nombre_empresa = "" }), 422);
        await factory.WithDb(async db => { Assert.Equal(1, await db.Propiedades.CountAsync()); Assert.Equal(0, await db.Ubicaciones.CountAsync()); Assert.Equal(1, await db.Propietarios.CountAsync()); });
    }
    [SqlCatalogFact] public async Task VersionsPreventLostUpdatesAndAvailabilityIsNotACrudField()
    {
        await using var factory = new SqlCatalogFactory(); using var client = await factory.Client();
        var property = await Body(await client.GetAsync("/api/propiedades/1"));
        var version = property.GetProperty("version").GetString(); var payload = Property(); payload["precio_venta"] = 10000;
        await Body(await Send(client, "PUT", "/api/propiedades/1", payload, version: version));
        await Body(await Send(client, "PUT", "/api/propiedades/1", payload, version: version), 412);
        var current = await Body(await client.GetAsync("/api/propiedades/1")); payload["estado"] = "Vendido";
        await Body(await Send(client, "PUT", "/api/propiedades/1", payload, version: current.GetProperty("version").GetString()), 409);
    }
    [SqlCatalogFact] public async Task MinimalSelectorsAndPublicCatalogDoNotExposeOwners()
    {
        await using var factory = new SqlCatalogFactory(); using var client = await factory.Client(permissions: ["acceso_propiedades"]);
        var options = await Body(await client.GetAsync("/api/catalogo/opciones-propiedad?kind=propietarios"));
        Assert.False(options.GetProperty("opciones").GetProperty("data")[0].TryGetProperty("ci", out _));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/propietarios")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        var data = await Body(await client.GetAsync("/api/public/catalogo/propiedades"));
        Assert.False(data.GetProperty("data")[0].TryGetProperty("propietarios", out _));
        await factory.WithDb(async db => { (await db.Propiedades.FindAsync(1))!.Activo = false; await db.SaveChangesAsync(); });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/public/catalogo/propiedades/1")).StatusCode);
    }
    [SqlCatalogFact] public async Task ConcurrentReservationsHaveOneWinnerAndAnotherActorCannotRelease()
    {
        await using var factory = new SqlCatalogFactory(); using var first = await factory.Client(); using var other = await factory.Client("2");
        var data = await Body(await first.GetAsync("/api/propiedades/1")); var version = data.GetProperty("version").GetString()!;
        var a = new ReserveRequest(Guid.NewGuid(), Guid.NewGuid(), version); var b = new ReserveRequest(Guid.NewGuid(), Guid.NewGuid(), version);
        var results = await Task.WhenAll(Send(first, "POST", "/internal/catalogo/v1/propiedades/1/reservas", a), Send(other, "POST", "/internal/catalogo/v1/propiedades/1/reservas", b));
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK); Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        var index = results[0].IsSuccessStatusCode ? 0 : 1; var winner = index == 0 ? first : other; var loser = index == 0 ? other : first;
        var reservation = await Body(results[index]); var operation = index == 0 ? a : b;
        var release = new ReservationRequest(operation.OperacionId, Guid.NewGuid(), reservation.GetProperty("fencing_token").GetInt64());
        var path = "/internal/catalogo/v1/reservas/" + reservation.GetProperty("reserva_id").GetString() + "/liberar";
        await Body(await Send(loser, "POST", path, release), 403);
        await Body(await Send(winner, "POST", path, release));
        await Body(await Send(winner, "POST", path, release));
        await factory.WithDb(async db => { Assert.Equal(0, await db.CatalogReservations.CountAsync(x => x.Vigente)); Assert.Equal("Disponible", (await db.Propiedades.FindAsync(1))!.Estado); });
    }
}
