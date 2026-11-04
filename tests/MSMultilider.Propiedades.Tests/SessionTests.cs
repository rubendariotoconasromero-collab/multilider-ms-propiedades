using System.Net;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using MSMultilider.Propiedades.Data;
using Xunit;
namespace MSMultilider.Propiedades.Tests;
public sealed class ApiFactory:WebApplicationFactory<Program> {
    private const string Key="fixture-properties-key-not-for-production-01234567890123456789";
    private readonly SqliteConnection db=new("Data Source=:memory:");
    public HttpStatusCode Status {get;set;}=HttpStatusCode.OK;
    public int Subject {get;set;}=1;
    public int Calls {get;private set;}
    protected override void ConfigureWebHost(IWebHostBuilder builder) {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(new Dictionary<string,string?> {
            ["Jwt:Key"]=Key,["Jwt:Issuer"]="tests",["Jwt:Audience"]="tests",["Logging:LogLevel:Default"]="Error"
        }));
        builder.ConfigureServices(services=> {
            db.Open();services.RemoveAll<DbContextOptions<ContextDatabase>>();
            services.AddDbContext<ContextDatabase>(o=>o.UseSqlite(db));
            services.AddHttpClient("identity-status").ConfigurePrimaryHttpMessageHandler(()=>new Handler(this));
        });
    }
    public HttpClient Client(string? permission="acceso_propiedades") {
        var client=CreateClient();using var scope=Services.CreateScope();scope.ServiceProvider.GetRequiredService<ContextDatabase>().Database.EnsureCreated();
        if(permission is not null) {
            var claims=new[]{new Claim("sub","1"),new Claim("jti",Guid.NewGuid().ToString()),new Claim("ver","0",ClaimValueTypes.Integer64),
                new Claim("iat",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),ClaimValueTypes.Integer64),new Claim("permission",permission)};
            var token=new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("tests","tests",claims,DateTime.UtcNow.AddSeconds(-1),DateTime.UtcNow.AddMinutes(10),
                new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),SecurityAlgorithms.HmacSha256)));
            client.DefaultRequestHeaders.Authorization=new("Bearer",token);
        }
        return client;
    }
    private sealed class Handler(ApiFactory factory):HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) {
            factory.Calls++;return Task.FromResult(new HttpResponseMessage(factory.Status){Content=JsonContent.Create(new {id=factory.Subject,estado=true,
                rolesPermisos=new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter).Claims.Where(x=>x.Type=="permission").Select(x=>new {nombrePermiso=x.Value})})});
        }
    }
    protected override void Dispose(bool disposing) {base.Dispose(disposing);if(disposing)db.Dispose();}
}
public sealed class SessionTests {
    [Fact] public async Task CatalogNeedsIdentityAndPermission() {
        using var api=new ApiFactory();using var anonymous=api.Client(null);Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("/api/propiedades")).StatusCode);
        using var wrong=api.Client("acceso_ciudades");Assert.Equal(HttpStatusCode.Forbidden,(await wrong.GetAsync("/api/propiedades")).StatusCode);
        using var valid=api.Client();Assert.Equal(HttpStatusCode.OK,(await valid.GetAsync("/api/propiedades")).StatusCode);
    }
    [Theory,InlineData(401,401),InlineData(500,503),InlineData(503,503),InlineData(302,503)]
    public async Task SessionStateIsCheckedBeforeCatalog(int upstream,int expected) {
        using var api=new ApiFactory {Status=(HttpStatusCode)upstream};using var client=api.Client();
        Assert.Equal(expected,(int)(await client.GetAsync("/api/propiedades")).StatusCode);Assert.Equal(1,api.Calls);
    }
    [Fact] public async Task SubjectCannotBeSubstituted() {
        using var api=new ApiFactory {Subject=2};using var client=api.Client();
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/propiedades")).StatusCode);
    }
}
