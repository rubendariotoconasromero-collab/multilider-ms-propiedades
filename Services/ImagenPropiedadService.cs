using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Infrastructure;
using MSMultilider.Propiedades.Models;
namespace MSMultilider.Propiedades.Services;

public sealed class ImagenPropiedadService(ContextDatabase db, CatalogMedia media) : IImagenPropiedadService
{
    public async Task<List<ImagenPropiedadDTO>> UploadManyAsync(int propertyId, IFormFileCollection files)
    {
        var property=await db.LockProperty(propertyId) ?? throw new CatalogException("Propiedad no encontrada.",404);
        CatalogException.Require(files.Count is >0 and <=10,"imagenes","Selecciona de una a diez imágenes.");
        var saved=new List<ImagenPropiedad>();var staged=new List<string>();
        try {
            var hasPrincipal=await db.ImagenesPropiedades.AnyAsync(x=>x.PropiedadId==propertyId && x.EsPrincipal);
            foreach(var file in files) {
                CatalogException.Require(file.Length is >0 and <=2048*1024,"imagenes","Cada imagen admite 2048 KiB.");
                var id=Guid.NewGuid();var temp=Path.Combine(media.Root,id.ToString("N")+".tmp");staged.Add(temp);
                await using(var output=new FileStream(temp,FileMode.CreateNew)) await file.CopyToAsync(output);
                var format=await CatalogMedia.Validate(temp,file.FileName);
                var key=$"objects/{id:N}.{format.Ext}";var target=media.PathFor(key);File.Move(temp,target);staged.Add(target);
                var image=new ImagenPropiedad {PublicId=id,PropiedadId=propertyId,StorageKey=key,ContentHash=format.Hash,
                    ContentType=format.Type,Size=file.Length,EsPrincipal=!hasPrincipal,CreatedAt=DateTime.UtcNow,UpdatedAt=DateTime.UtcNow};
                hasPrincipal=true;image.Url=$"/api/public/catalogo/imagenes/{id:D}/{format.Hash}";
                db.ImagenesPropiedades.Add(image);saved.Add(image);
            }
            property.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();
            return saved.Select(x=>CatalogMedia.Metadata(x,property.Activo)).ToList();
        } catch {
            foreach(var path in staged)File.Delete(path);throw;
        } finally {foreach(var path in staged.Where(x=>x.EndsWith(".tmp",StringComparison.Ordinal)))File.Delete(path);}
    }
    public async Task<bool> DeleteAsync(int id)
    {
        var image=await db.ImagenesPropiedades.FindAsync(id);if(image is null)return false;
        var property=await db.LockProperty(image.PropiedadId) ?? throw new CatalogException("Propiedad no encontrada.",404);
        if(image.StorageKey is {} key)db.MediaCleanups.Add(new MediaCleanup{StorageKey=key});
        var principal=image.EsPrincipal;db.ImagenesPropiedades.Remove(image);await db.SaveChangesAsync();
        if(principal && await db.ImagenesPropiedades.Where(x=>x.PropiedadId==property.Id).OrderBy(x=>x.Id).FirstOrDefaultAsync() is {} replacement) replacement.EsPrincipal=true;
        property.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();return true;
    }
    public async Task<bool> SetPrincipalAsync(int id)
    {
        var image=await db.ImagenesPropiedades.FindAsync(id);if(image is null)return false;
        var property=await db.LockProperty(image.PropiedadId) ?? throw new CatalogException("Propiedad no encontrada.",404);
        await db.ImagenesPropiedades.Where(x=>x.PropiedadId==image.PropiedadId).ExecuteUpdateAsync(x=>x.SetProperty(i=>i.EsPrincipal,false));
        image.EsPrincipal=true;db.Entry(image).Property(x=>x.EsPrincipal).IsModified=true;
        property.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();return true;
    }
}
