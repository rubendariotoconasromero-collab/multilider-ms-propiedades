using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MSMultilider.Propiedades.Security;

public static class ComercialCertificate
{
    public static bool Trusted(X509Certificate2 certificate, IConfiguration config)
    {
        var pins = (config["Reservations:ComercialCertificateSha256"] ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var now = DateTime.UtcNow;
        return certificate.NotBefore.ToUniversalTime() <= now && certificate.NotAfter.ToUniversalTime() > now &&
            certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().Any(x => x.EnhancedKeyUsages.Cast<Oid>().Any(oid => oid.Value == "1.3.6.1.5.5.7.3.2")) &&
            pins.Contains(certificate.GetCertHashString(HashAlgorithmName.SHA256), StringComparer.OrdinalIgnoreCase);
    }
}
public sealed class ComercialCaller(IConfiguration config) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (string.IsNullOrWhiteSpace(config["Reservations:ComercialCertificateSha256"]))
        {
            context.Result = new ObjectResult(new { message = "Canal de reservas no configurado.", code = "INTEGRATION_NOT_READY" }) { StatusCode = 503 }; return;
        }
        var certificate = await context.HttpContext.Connection.GetClientCertificateAsync();
        if (!context.HttpContext.Request.IsHttps || certificate is null || !ComercialCertificate.Trusted(certificate, config))
            context.Result = new ObjectResult(new { message = "Llamador de reservas no autorizado." }) { StatusCode = 403 };
    }
}
