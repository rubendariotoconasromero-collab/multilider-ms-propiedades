using System.Text.Json;
namespace MSMultilider.Propiedades.Infrastructure;
public static class CatalogFields {
    public static bool Has(IHttpContextAccessor accessor,string field)=>accessor.HttpContext?.Items["catalog.fields"] is not HashSet<string> fields || fields.Contains(field);
    public static HashSet<string> Capture(JsonElement value,string prefix="") {
        var fields=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if(value.ValueKind!=JsonValueKind.Object)return fields;
        foreach(var property in value.EnumerateObject()) {var path=prefix+property.Name;fields.Add(path);if(property.Value.ValueKind==JsonValueKind.Object)fields.UnionWith(Capture(property.Value,path+"."));}
        return fields;
    }
}
