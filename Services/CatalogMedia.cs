using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Infrastructure;
using StbImageSharp;

namespace MSMultilider.Propiedades.Services;

public sealed class CatalogMedia
{
    public string Root { get; }
    public CatalogMedia(IConfiguration config, IWebHostEnvironment environment)
    {
        var configured = config["Catalog:StorageRoot"];
        if (string.IsNullOrWhiteSpace(configured) && environment.IsProduction())
            throw new InvalidOperationException("Configure Catalog:StorageRoot outside the release directory.");
        Root = Path.GetFullPath(configured ?? Path.Combine(environment.ContentRootPath, ".artifacts", "catalog-media"));
        Directory.CreateDirectory(Path.Combine(Root, "objects"));
    }
    public string PathFor(string key)
    {
        if (!Regex.IsMatch(key, "^objects/[a-f0-9]{32}\\.(jpg|png|gif)$", RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Invalid storage reference.");
        return Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
    }
    public static ImagenPropiedadDTO Metadata(Models.ImagenPropiedad image, bool active) => new()
    {
        Id = image.Id, PropiedadId = image.PropiedadId, EsPrincipal = image.EsPrincipal, PublicId = image.PublicId,
        Url = active && image.Publicada && image.ContentHash is not null
            ? $"/api/public/catalogo/imagenes/{image.PublicId:D}/{image.ContentHash}" : "",
        PreviewUrl = active && image.Publicada && image.ContentHash is not null ? null : $"/api/catalogo/imagenes/{image.Id}/contenido"
    };
    public static async Task<(string Ext, string Type, string Hash)> Validate(string path, string name)
    {
        if (new FileInfo(path).Length < 8) throw new CatalogException("Imagen inválida.");
        var bytes = new byte[8];
        await using (var stream = File.OpenRead(path)) await stream.ReadExactlyAsync(bytes);
        var ext = bytes.AsSpan(0, 4).SequenceEqual(new byte[] { 137, 80, 78, 71 }) ? "png" :
            bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255 ? "jpg" :
            System.Text.Encoding.ASCII.GetString(bytes, 0, 3) == "GIF" ? "gif" : "";
        var original = Path.GetExtension(name).ToLowerInvariant();
        if (ext == "" || !(original == "." + ext || ext == "jpg" && original == ".jpeg"))
            throw new CatalogException("Usa una imagen JPEG, PNG o GIF válida.", errors: new() { ["imagenes"] = ["Formato no permitido."] });
        try
        {
            using var source = File.OpenRead(path);
            var info = ImageInfo.FromStream(source);
            if (info is null || info.Value.Width <= 0 || info.Value.Height <= 0 || (long)info.Value.Width * info.Value.Height > 20000000)
                throw new InvalidDataException();
            source.Position = 0;
            _ = ImageResult.FromStream(source, ColorComponents.RedGreenBlueAlpha);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            throw new CatalogException("La imagen está dañada o excede 20 megapíxeles.", errors: new() { ["imagenes"] = ["Contenido inválido."] });
        }
        await using var input = File.OpenRead(path);
        return (ext, ext == "jpg" ? "image/jpeg" : "image/" + ext, Convert.ToHexString(await SHA256.HashDataAsync(input)));
    }
    public async Task Cleanup(ContextDatabase db, CancellationToken ct = default)
    {
        foreach (var row in await db.MediaCleanups.OrderBy(x => x.CreatedAt).Take(100).ToListAsync(ct))
        {
            if (!await db.ImagenesPropiedades.AnyAsync(x => x.StorageKey == row.StorageKey, ct)) File.Delete(PathFor(row.StorageKey));
            db.MediaCleanups.Remove(row);
        }
        await db.SaveChangesAsync(ct);
        foreach (var temp in Directory.EnumerateFiles(Root, "*.tmp"))
            if (Regex.IsMatch(Path.GetFileName(temp), "^[a-f0-9]{32}\\.tmp$") && File.GetLastWriteTimeUtc(temp) < DateTime.UtcNow.AddDays(-1)) File.Delete(temp);
        foreach (var path in Directory.EnumerateFiles(Path.Combine(Root, "objects")))
        {
            var key = "objects/" + Path.GetFileName(path);
            if (!Regex.IsMatch(key, "^objects/[a-f0-9]{32}\\.(jpg|png|gif)$") || File.GetLastWriteTimeUtc(path) > DateTime.UtcNow.AddDays(-1)) continue;
            if (!await db.ImagenesPropiedades.AnyAsync(x => x.StorageKey == key, ct)) File.Delete(PathFor(key));
        }
    }
}
