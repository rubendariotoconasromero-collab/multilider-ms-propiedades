using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface IImagenPropiedadService
{
    Task<List<ImagenPropiedadDTO>> UploadManyAsync(int propiedadId, IFormFileCollection files);
    Task<bool> DeleteAsync(int id);
    Task<bool> SetPrincipalAsync(int id);
}
