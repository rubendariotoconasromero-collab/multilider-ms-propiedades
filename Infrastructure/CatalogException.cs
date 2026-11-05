using Microsoft.EntityFrameworkCore;

namespace MSMultilider.Propiedades.Infrastructure;

public sealed class CatalogException(string message, int status = 422, string code = "VALIDATION_ERROR",
    Dictionary<string, string[]>? errors = null) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
    public Dictionary<string, string[]> Errors { get; } = errors ?? [];
    public static void Require(bool condition, string field, string message)
    {
        if (!condition) throw new CatalogException("Verifica los datos proporcionados.", errors: new() { [field] = [message] });
    }
}

public sealed class CatalogErrors(RequestDelegate next, ILogger<CatalogErrors> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            var status = error is CatalogException known ? known.Status : error switch
            {
                DbUpdateConcurrencyException => 409, DbUpdateException => 409,
                KeyNotFoundException => 404, System.Text.Json.JsonException => 422, _ => 503
            };
            if (error is not CatalogException && status >= 500)
                logger.LogError("Catalog request failed: {FailureType}; correlation {Correlation}", error.GetType().Name, context.TraceIdentifier);
            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new
            {
                message = error is CatalogException c ? c.Message : status == 409 ? "Los datos cambiaron o la referencia ya existe." : status == 404 ? "Recurso no encontrado." : "El catálogo no está disponible.",
                code = error is CatalogException e ? e.Code : status == 503 ? "SERVICE_UNAVAILABLE" : "CATALOG_CONFLICT",
                errors = error is CatalogException validation ? validation.Errors : new Dictionary<string, string[]>(),
                correlation_id = context.TraceIdentifier
            });
        }
    }
}
