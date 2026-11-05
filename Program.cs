using Multilider.Operations;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Security;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=2*1024*1024);

// SQL Server
var connStr = builder.Configuration.GetConnectionString("SqlServer")!;
builder.Services.AddDbContext<ContextDatabase>(opt =>
    opt.UseSqlServer(connStr));

// Inyección de dependencias
builder.Services.AddScoped<ICiudadService, CiudadService>();
builder.Services.AddScoped<IDistritoService, DistritoService>();
builder.Services.AddScoped<ISectorUrbanoService, SectorUrbanoService>();
builder.Services.AddScoped<IPropietarioService, PropietarioService>();
builder.Services.AddScoped<ICaracteristicaService, CaracteristicaService>();
builder.Services.AddScoped<PropiedadService>();
builder.Services.AddScoped<IPropiedadService>(sp=>sp.GetRequiredService<PropiedadService>());
builder.Services.AddScoped<IImagenPropiedadService, ImagenPropiedadService>();
builder.Services.AddScoped<IUbicacionService, UbicacionService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o=>Multilider.Identity.SessionValidation.Configure(o,builder.Configuration));
builder.Services.AddAuthorization(o=> {
    foreach(var permission in new[]{"acceso_propiedades","acceso_propietarios","acceso_ciudades","acceso_zonas","acceso_caracteristicas","acceso_ventas"})
        o.AddPolicy(permission,p=>p.RequireAuthenticatedUser().RequireClaim("permission",permission));
});

// CORS
builder.Services.AddCors(options =>
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:5173")
              .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CatalogMedia>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<LegacyMediaImport>();
if(builder.Configuration.GetValue<bool>("Catalog:MaintenanceEnabled")) builder.Services.AddHostedService<CatalogMaintenance>();
builder.Services.AddScoped<ComercialCaller>();
builder.Services.AddScoped<CatalogValidation>();
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => {
    o.MultipartBodyLengthLimit=20*1024*1024+65536;o.ValueCountLimit=100;
});
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory=context =>
    new Microsoft.AspNetCore.Mvc.UnprocessableEntityObjectResult(new {message="Verifica los datos proporcionados.",code="VALIDATION_ERROR",
        errors=context.ModelState.Keys.ToDictionary(k=>string.IsNullOrEmpty(k)?"request":System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(k.Replace("$.","")),_=>new[]{"El valor proporcionado no es válido."})}));
var certificatePath=builder.Configuration["Reservations:ServerCertificatePath"];
if(!string.IsNullOrWhiteSpace(certificatePath)) {
    var certificate=X509CertificateLoader.LoadPkcs12FromFile(certificatePath,builder.Configuration["Reservations:ServerCertificatePassword"],OperatingSystem.IsWindows()?X509KeyStorageFlags.DefaultKeySet:X509KeyStorageFlags.EphemeralKeySet);
    builder.WebHost.ConfigureKestrel(o=>o.ConfigureHttpsDefaults(https=> {
        https.ServerCertificate=certificate;
        https.ClientCertificateMode=Microsoft.AspNetCore.Server.Kestrel.Https.ClientCertificateMode.AllowCertificate;
        https.ClientCertificateValidation=(client,_,_)=>ComercialCertificate.Trusted(client,builder.Configuration);
    }));
}
builder.Services.AddControllers(o=>o.Filters.Add<CatalogValidation>())
    .AddJsonOptions(opt =>
        {opt.JsonSerializerOptions.PropertyNamingPolicy=System.Text.Json.JsonNamingPolicy.SnakeCaseLower;
        opt.JsonSerializerOptions.Converters.Add(new CatalogBooleanConverter());
        opt.JsonSerializerOptions.Converters.Add(new CatalogNullableDecimalConverter());
        opt.JsonSerializerOptions.Converters.Add(new CatalogNullableIntConverter());} );

// Swagger con JWT
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "MSMultilider.Propiedades", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT: 'Bearer {token}'",
        Name = "Authorization", In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey, Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {{
        new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
        Array.Empty<string>()
    }});
});

builder.Services.AddHttpClient("identity-status",c=> {
    c.BaseAddress=new Uri((builder.Configuration["Services:Seguridad"] ?? "http://localhost:5211").TrimEnd('/')+"/");
    c.Timeout=TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(()=>new SocketsHttpHandler {AllowAutoRedirect=false,ConnectTimeout=TimeSpan.FromSeconds(2)});
builder.Services.AddSingleton<OperationChannel>();
builder.WebHost.ConfigureKestrel((context,options)=>OperationProtocol.ConfigureTls(context,options,builder.Configuration));
var app = builder.Build();
if(args.Contains("--preflight-f5")) {
    await using var scope=app.Services.CreateAsyncScope();
    await OperationProtocol.PrintPreflight(scope.ServiceProvider.GetRequiredService<ContextDatabase>(),builder.Configuration,"propiedades");
    return;
}

if(args.Contains("--migrate-catalog")) {
    await using var scope=app.Services.CreateAsyncScope();
    await CatalogMigrations.Apply(scope.ServiceProvider.GetRequiredService<ContextDatabase>());
    return;
}
if(args.Contains("--import-media")) {await using var scope=app.Services.CreateAsyncScope();Console.WriteLine("Imported media: "+await scope.ServiceProvider.GetRequiredService<LegacyMediaImport>().Run());return;}
if(args.Contains("--expire-reservations") || args.Contains("--cleanup-media")) {
    await using var scope=app.Services.CreateAsyncScope();
    if(args.Contains("--expire-reservations")) await scope.ServiceProvider.GetRequiredService<ReservationService>().Expire(default);
    if(args.Contains("--cleanup-media")) await scope.ServiceProvider.GetRequiredService<CatalogMedia>().Cleanup(scope.ServiceProvider.GetRequiredService<ContextDatabase>());
    return;
}
app.UseMiddleware<CatalogErrors>();

app.UseSwagger();
app.UseSwaggerUI();

// Files are served by catalog endpoints with publication/authorization checks.
app.UseCors("AllowFrontend");
app.UseMiddleware<OperationProtocolMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<CatalogMutation>();
app.MapControllers();
app.MapGet("/health",()=>Results.Ok(new {service="Propiedades",status="ok"})).AllowAnonymous();
app.MapGet("/health/ready",async(ContextDatabase db,CancellationToken ct)=> {
    if(!await db.Database.CanConnectAsync(ct) || (await db.Database.GetPendingMigrationsAsync(ct)).Any() ||
        await db.ImagenesPropiedades.AnyAsync(x=>x.StorageKey==null,ct))return Results.StatusCode(503);
    return Results.Ok(new {status="ready"});
}).RequireAuthorization("acceso_propiedades");

// Puerto 5212
foreach(var address in (builder.Configuration["urls"] ?? "http://localhost:5212").Split(';',StringSplitOptions.RemoveEmptyEntries)) app.Urls.Add(address);
if(builder.Configuration.GetValue<int>("Reservations:HttpsPort") is >0 and var tlsPort) app.Urls.Add($"https://127.0.0.1:{tlsPort}");
app.Run();
public partial class Program { }
