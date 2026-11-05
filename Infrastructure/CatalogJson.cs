using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MSMultilider.Propiedades.Infrastructure;

public sealed class CatalogBooleanConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader r, Type type, JsonSerializerOptions options) => r.TokenType switch
    {
        JsonTokenType.True => true, JsonTokenType.False => false,
        JsonTokenType.Number when r.TryGetInt32(out var value) && value is 0 or 1 => value == 1,
        JsonTokenType.String when r.GetString() is "0" or "1" => r.GetString() == "1",
        _ => throw new JsonException("Booleano inválido.")
    };
    public override void Write(Utf8JsonWriter w, bool value, JsonSerializerOptions options) => w.WriteBooleanValue(value);
}
public sealed class CatalogNullableDecimalConverter : JsonConverter<decimal?>
{
    public override decimal? Read(ref Utf8JsonReader r, Type type, JsonSerializerOptions options) => r.TokenType switch
    {
        JsonTokenType.Null => null, JsonTokenType.Number => r.GetDecimal(),
        JsonTokenType.String when string.IsNullOrWhiteSpace(r.GetString()) => null,
        JsonTokenType.String when decimal.TryParse(r.GetString(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var value) => value,
        _ => throw new JsonException("Número inválido.")
    };
    public override void Write(Utf8JsonWriter w, decimal? value, JsonSerializerOptions options) { if (value is decimal n) w.WriteNumberValue(n); else w.WriteNullValue(); }
}
public sealed class CatalogNullableIntConverter : JsonConverter<int?>
{
    public override int? Read(ref Utf8JsonReader r, Type type, JsonSerializerOptions options) => r.TokenType switch
    {
        JsonTokenType.Null => null, JsonTokenType.Number => r.GetInt32(),
        JsonTokenType.String when string.IsNullOrWhiteSpace(r.GetString()) => null,
        JsonTokenType.String when int.TryParse(r.GetString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) => value,
        _ => throw new JsonException("Entero inválido.")
    };
    public override void Write(Utf8JsonWriter w, int? value, JsonSerializerOptions options) { if (value is int n) w.WriteNumberValue(n); else w.WriteNullValue(); }
}
