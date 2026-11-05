using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;
namespace MSMultilider.Propiedades.Services;
public sealed record LegacyMediaItem(int Id,string Path,string Sha256);
public sealed record LegacyMediaManifest(string Database,LegacyMediaItem[] Images);
public sealed class LegacyMediaImport(ContextDatabase db,CatalogMedia media,IConfiguration config) {
    public async Task<int> Run(CancellationToken ct=default) {
        var root=System.IO.Path.GetFullPath(config["Catalog:LegacyRoot"]??throw new InvalidOperationException("LegacyRoot required."));
        var manifest=JsonSerializer.Deserialize<LegacyMediaManifest>(await File.ReadAllTextAsync(config["Catalog:LegacyManifest"]??throw new InvalidOperationException("LegacyManifest required."),ct),new JsonSerializerOptions(JsonSerializerDefaults.Web))??throw new InvalidDataException();
        if(manifest.Database!=db.Database.GetDbConnection().Database||manifest.Images.Select(x=>x.Id).Distinct().Count()!=manifest.Images.Length)throw new InvalidOperationException("Manifest database/IDs do not match.");
        foreach(var item in manifest.Images) {
            if(item.Id<1||item.Path.Contains('\\')||item.Path.StartsWith('/')||item.Path.Split('/').Any(x=>x is ".." or "." or ""))throw new InvalidDataException("Invalid manifest path.");
            var source=System.IO.Path.GetFullPath(System.IO.Path.Combine(root,item.Path));
            if(!source.StartsWith(root+System.IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Path outside legacy root.");
            for(var part=new FileInfo(source) as FileSystemInfo;part is not null;part=part is FileInfo f?f.Directory:((DirectoryInfo)part).Parent){if(part.LinkTarget is not null)throw new InvalidDataException("Symbolic links are not accepted.");if(part.FullName==root)break;}
            if(new FileInfo(source).Length>2048*1024)throw new InvalidDataException("Legacy photo exceeds 2 MiB.");
            var format=await CatalogMedia.Validate(source,item.Path);
            if(!string.Equals(format.Hash,item.Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Legacy checksum differs.");
        }
        await using var tx=await db.Database.BeginTransactionAsync(ct);await db.LockCatalog(ct);
        var rows=await db.ImagenesPropiedades.Where(x=>x.StorageKey==null).ToListAsync(ct);
        if(rows.Any(x=>!manifest.Images.Any(i=>i.Id==x.Id)))throw new InvalidDataException("Manifest does not cover every legacy photo.");
        foreach(var item in manifest.Images) {
            var image=await db.ImagenesPropiedades.FindAsync([item.Id],ct)??throw new InvalidDataException("Unknown image ID.");
            if(image.StorageKey is not null){if(!string.Equals(image.ContentHash,item.Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Already imported checksum differs.");continue;}
            var source=System.IO.Path.Combine(root,item.Path);var format=await CatalogMedia.Validate(source,item.Path);
            var key=$"objects/{image.PublicId:N}.{format.Ext}";var target=media.PathFor(key);
            if(File.Exists(target)){await using var f=File.OpenRead(target);if(Convert.ToHexString(await SHA256.HashDataAsync(f,ct))!=format.Hash)throw new InvalidDataException("Stored checksum differs.");}else File.Copy(source,target,false);
            image.StorageKey=key;image.ContentHash=format.Hash;image.ContentType=format.Type;image.Size=new FileInfo(source).Length;
            image.Url=$"/api/public/catalogo/imagenes/{image.PublicId:D}/{format.Hash}";image.UpdatedAt=DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return rows.Count;
    }
}
