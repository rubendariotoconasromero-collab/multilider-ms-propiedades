using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Models;

namespace MSMultilider.Propiedades.Services;

public class ImagenPropiedadService(ContextDatabase db, IWebHostEnvironment env) : IImagenPropiedadService
{
    public async Task<List<ImagenPropiedadDTO>> UploadManyAsync(int propiedadId, IFormFileCollection files)
    {
        var uploadsPath = Path.Combine(env.WebRootPath, "uploads", "propiedades");
        Directory.CreateDirectory(uploadsPath);

        var result = new List<ImagenPropiedadDTO>();
        foreach (var file in files)
        {
            if (file.Length == 0) continue;

            var ext = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsPath, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            var imagen = new ImagenPropiedad
            {
                PropiedadId = propiedadId,
                Url = $"/uploads/propiedades/{fileName}",
                EsPrincipal = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.ImagenesPropiedades.Add(imagen);
            await db.SaveChangesAsync();

            result.Add(new ImagenPropiedadDTO
            {
                Id = imagen.Id, PropiedadId = imagen.PropiedadId,
                Url = imagen.Url, EsPrincipal = imagen.EsPrincipal
            });
        }
        return result;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var imagen = await db.ImagenesPropiedades.FindAsync(id);
        if (imagen is null) return false;

        try
        {
            var localPath = Path.Combine(env.WebRootPath, imagen.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(localPath)) File.Delete(localPath);
        }
        catch { /* ignore path resolution errors */ }

        db.ImagenesPropiedades.Remove(imagen);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetPrincipalAsync(int id)
    {
        var imagen = await db.ImagenesPropiedades.FindAsync(id);
        if (imagen is null) return false;

        await db.ImagenesPropiedades
            .Where(i => i.PropiedadId == imagen.PropiedadId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.EsPrincipal, false));

        imagen.EsPrincipal = true;
        imagen.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
