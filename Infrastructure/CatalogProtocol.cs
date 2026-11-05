using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MSMultilider.Propiedades.Infrastructure;

public static class CatalogProtocol
{
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string Owner(ClaimsPrincipal user) => Hash(user.FindFirstValue("iss") + "|" + user.FindFirstValue("sub"));
    public static string Key(string owner, Guid command) => Hash(owner + "|" + command.ToString("D"));
    public static string Version(byte[] version) => Convert.ToBase64String(version);
    public static string ETag(byte[] version) => "\"" + Version(version) + "\"";
    public static void Match(HttpContext context, byte[] version)
    {
        var match = context.Request.Headers.IfMatch.ToString();
        if (string.IsNullOrEmpty(match)) throw new CatalogException("Vuelve a cargar la propiedad antes de guardar.", 428, "VERSION_REQUIRED");
        if (match != ETag(version)) throw new CatalogException("La propiedad cambió. Actualiza antes de guardar.", 412, "VERSION_CONFLICT");
    }
    private static readonly HashSet<string> DecimalFields=new(StringComparer.OrdinalIgnoreCase){"precio_venta","superficie_m2","superficie_construida_m2","frente_mts","fondo_mts","PrecioEsperado","precio_esperado"};
    public static string Canonical(JsonElement element,string? field=null) => element.ValueKind switch
    {
        JsonValueKind.Object => "{" + string.Join(",", element.EnumerateObject().OrderBy(x => x.Name, StringComparer.Ordinal)
            .Select(x => JsonSerializer.Serialize(x.Name) + ":" + Canonical(x.Value,x.Name))) + "}",
        JsonValueKind.Array => "[" + string.Join(",", element.EnumerateArray().Select(x=>Canonical(x,field))) + "]",
        JsonValueKind.String when field is not null && DecimalFields.Contains(field) && decimal.TryParse(element.GetString(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var numberString) => numberString.ToString("G29",System.Globalization.CultureInfo.InvariantCulture),
        JsonValueKind.Number => element.TryGetDecimal(out var number) ? number.ToString("G29", System.Globalization.CultureInfo.InvariantCulture) : throw new JsonException("Número fuera de rango."),
        _ => element.GetRawText()
    };
}
