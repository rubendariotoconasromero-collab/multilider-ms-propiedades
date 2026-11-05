using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Models;
using Xunit;

namespace MSMultilider.Propiedades.Tests;

public sealed class SqlCatalogFactAttribute : FactAttribute
{
    public SqlCatalogFactAttribute() { if (Environment.GetEnvironmentVariable("MULTILIDER_SQLSERVER_TESTS") != "1") Skip = "Requires isolated SQL Server tests."; }
}
public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => Now;
}
public sealed class SqlCatalogFactory : WebApplicationFactory<Program>
{
    public const string Key = "fixture-f4-identity-signing-key-not-for-production-012345678901234567890";
    public readonly string DatabaseName = "multilider_catalog_f4_test_" + Guid.NewGuid().ToString("N");
    public string Connection => $"Server=localhost;Database={DatabaseName};Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5";
    public readonly string Storage = Path.Combine(Path.GetTempPath(), "multilider-catalog-f4-tests", Guid.NewGuid().ToString("N"));
    public readonly TestClock Clock = new();
    public readonly X509Certificate2 Certificate;
    public bool Initialized { get; private set; }
    public SqlCatalogFactory()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Comercial F4 fixture", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.2") }, true));
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));
        Certificate = X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pfx), null, X509KeyStorageFlags.EphemeralKeySet);
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?> {
            ["Jwt:Key"]=Key,["Jwt:Issuer"]="f4-tests",["Jwt:Audience"]="f4-tests",["ConnectionStrings:SqlServer"]=Connection,
            ["Catalog:StorageRoot"]=Storage,["Reservations:ComercialCertificateSha256"]=Certificate.GetCertHashString(HashAlgorithmName.SHA256),
            ["Logging:LogLevel:Default"]="Error"
        }));
        builder.ConfigureServices(services => {
            services.RemoveAll<DbContextOptions<ContextDatabase>>(); services.AddDbContext<ContextDatabase>(o => o.UseSqlServer(Connection));
            services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IStartupFilter>(new TestTls(this));
            services.AddHttpClient("identity-status").ConfigurePrimaryHttpMessageHandler(() => new Status());
        });
    }
    public async Task<HttpClient> Client(string subject = "1", string[]? permissions = null)
    {
        var client = CreateClient();
        if (!Initialized)
        {
            await using var scope = Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ContextDatabase>();
            var creator=db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
            if(!await creator.ExistsAsync())await creator.CreateAsync();
            await CatalogMigrations.Apply(db);
            var city = new Ciudad { Nombre = "Ciudad fixture", Departamento = "Prueba" };
            var district = new Distrito { Nombre = "Distrito fixture", Ciudad = city };
            var sector = new SectorUrbano { Nombre = "Sector fixture", Distrito = district, Tipo = "Barrio" };
            var owner = new Propietario { NombreCompleto = "Owner fixture", Ci = "F4-CI", Tipo = "persona_natural" };
            db.Propiedades.Add(new Propiedad { Codigo = "LEGACY-F4", SectorUrbano = sector, Propietarios = [owner], Tipo = "Lote", Estado = "Disponible", Moneda = "BOB", PrecioVenta = 10000, SuperficieM2 = 200 });
            db.Caracteristicas.Add(new Caracteristica { Nombre = "Agua", Tipo = "Servicio" });
            await db.SaveChangesAsync(); Initialized = true;
        }
        client.DefaultRequestHeaders.Authorization = new("Bearer", Token(subject, permissions ?? ["acceso_propiedades", "acceso_ventas", "acceso_propietarios", "acceso_ciudades", "acceso_zonas", "acceso_caracteristicas"]));
        client.DefaultRequestHeaders.Add("X-Test-Certificate", "valid");
        return client;
    }
    public async Task WithDb(Func<ContextDatabase, Task> action)
    { await using var scope = Services.CreateAsyncScope(); await action(scope.ServiceProvider.GetRequiredService<ContextDatabase>()); }
    public static string Token(string subject, string[] permissions)
    {
        var now = DateTime.UtcNow;
        var claims = new List<Claim> { new("sub", subject), new("jti", Guid.NewGuid().ToString()), new("ver", "0", ClaimValueTypes.Integer64), new("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64) };
        claims.AddRange(permissions.Select(x => new Claim("permission", x)));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("f4-tests", "f4-tests", claims, now.AddSeconds(-1), now.AddHours(1), new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256)));
    }
    private sealed class TestTls(SqlCatalogFactory factory) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app => {
            app.Use(async (context, continuation) => {
                if (context.Request.Headers["X-Test-Certificate"] == "valid") { context.Request.Scheme = "https"; context.Connection.ClientCertificate = factory.Certificate; }
                await continuation();
            }); next(app);
        };
    }
    private sealed class Status : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = int.Parse(jwt.Subject), estado = true,
                rolesPermisos = jwt.Claims.Where(x => x.Type == "permission").Select(x => new { nombrePermiso = x.Value }) }) });
        }
    }
    public override async ValueTask DisposeAsync()
    {
        const string prefix = "multilider_catalog_f4_test_";
        if (!DatabaseName.StartsWith(prefix, StringComparison.Ordinal) || !Guid.TryParseExact(DatabaseName[prefix.Length..], "N", out _)) throw new InvalidOperationException("Unsafe test cleanup.");
        await using (var db = new ContextDatabase(new DbContextOptionsBuilder<ContextDatabase>().UseSqlServer(Connection).Options)) {
            await db.Database.EnsureDeletedAsync();
        }
        await base.DisposeAsync(); Certificate.Dispose();
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "multilider-catalog-f4-tests")) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(Storage);
        if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Unsafe storage cleanup.");
        if (Directory.Exists(target)) Directory.Delete(target, true);
    }
}
