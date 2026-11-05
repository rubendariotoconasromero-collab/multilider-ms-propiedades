using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Infrastructure;

// One SQL transaction covers the mutation, idempotency receipt and response publication.
// The catalog mutex serializes administrative writers, including numeric code allocation.
public sealed class CatalogMutation(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ContextDatabase db)
    {
        if (!IsMutation(context)) { await next(context); return; }
        var rawKey = context.Request.Headers["Idempotency-Key"].ToString();
        Guid? commandId = null;
        if (rawKey != "")
        {
            if (!Guid.TryParse(rawKey, out var parsed) || parsed == Guid.Empty)
                throw new CatalogException("Idempotency-Key debe ser un UUID.");
            commandId = parsed;
        }
        var fingerprint = await Fingerprint(context);
        var owner = CatalogProtocol.Owner(context.User);
        var key = commandId.HasValue ? CatalogProtocol.Key(owner, commandId.Value) : "";
        await using var tx = await db.Database.BeginTransactionAsync(context.RequestAborted);
        await db.LockCatalog(context.RequestAborted);
        if (commandId.HasValue && await db.CatalogCommands.FindAsync([key], context.RequestAborted) is { } old)
        {
            if (old.RequestHash != fingerprint) throw new CatalogException("La clave ya identifica otros datos.", 409, "IDEMPOTENCY_KEY_REUSED");
            context.Response.StatusCode = old.Status;
            context.Response.ContentType = "application/json";
            context.Response.Headers["Idempotency-Replayed"] = "true";
            if (old.ETag is not null) context.Response.Headers.ETag = old.ETag;
            await tx.CommitAsync(context.RequestAborted);
            await context.Response.WriteAsync(old.Result, context.RequestAborted);
            return;
        }
        var output = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
            if (context.Response.StatusCode >= 400) { await tx.RollbackAsync(); }
            else
            {
                if (commandId.HasValue)
                {
                    buffer.Position = 0;
                    var result = await new StreamReader(buffer, leaveOpen: true).ReadToEndAsync(context.RequestAborted);
                    db.CatalogCommands.Add(new CatalogCommand { Key = key, Owner = owner, CommandId = commandId.Value,
                        RequestHash = fingerprint, Result = result, Status = context.Response.StatusCode,
                        RequiredPermission = Permission(context.Request.Path),
                        ETag = context.Response.Headers.ETag.ToString() is { Length: > 0 } tag ? tag : null });
                    await db.SaveChangesAsync(context.RequestAborted);
                }
                await tx.CommitAsync(context.RequestAborted);
            }
            context.Response.Body = output;
            buffer.Position = 0;
            await buffer.CopyToAsync(output, context.RequestAborted);
        }
        finally { context.Response.Body = output; }
    }
    private static string Permission(PathString path) => path.ToString().Split('/')[2].ToLowerInvariant() switch {
        "propietarios"=>"acceso_propietarios", "ciudades"=>"acceso_ciudades", "distritos" or "sectores-urbanos"=>"acceso_zonas",
        "caracteristicas"=>"acceso_caracteristicas", _=>"acceso_propiedades"
    };
    private static bool IsMutation(HttpContext c) => c.GetEndpoint() is not null && c.User.Identity?.IsAuthenticated == true &&
        !HttpMethods.IsGet(c.Request.Method) && !HttpMethods.IsHead(c.Request.Method) && !HttpMethods.IsOptions(c.Request.Method) &&
        new[] { "/api/propiedades", "/api/propietarios", "/api/ubicaciones", "/api/ciudades", "/api/distritos", "/api/sectores-urbanos", "/api/caracteristicas" }
            .Any(prefix => c.Request.Path.StartsWithSegments(prefix));

    private static async Task<string> Fingerprint(HttpContext context)
    {
        string body = "";
        if (context.Request.HasFormContentType)
        {
            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            CatalogException.Require(form.Files.Count <= 10, "imagenes", "Máximo diez archivos.");
            var parts = new List<string>();
            foreach (var item in form.OrderBy(x => x.Key)) parts.Add(item.Key + "=" + item.Value);
            foreach (var file in form.Files)
            {
                if (file.Length > 2048 * 1024) throw new CatalogException("La imagen supera 2048 KiB.", 413, "IMAGE_TOO_LARGE");
                await using var input = file.OpenReadStream();
                parts.Add(Convert.ToHexString(await SHA256.HashDataAsync(input, context.RequestAborted)));
            }
            body = string.Join("|", parts.Order(StringComparer.Ordinal));
        }
        else if (context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
        {
            if (context.Request.ContentLength > 2 * 1024 * 1024) throw new CatalogException("Cuerpo excesivo.", 413);
            context.Request.EnableBuffering();
            using var json = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
            if(json.RootElement.ValueKind==JsonValueKind.Object) context.Items["catalog.fields"]=CatalogFields.Capture(json.RootElement);
            body = CatalogProtocol.Canonical(json.RootElement);
            context.Request.Body.Position = 0;
        }
        return CatalogProtocol.Hash(context.Request.Method + "|" + context.Request.Path + "|" + context.Request.Headers.IfMatch + "|" + body);
    }
}
