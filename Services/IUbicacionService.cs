using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface IUbicacionService
{
    Task<UbicacionDTO> CreateAsync(UbicacionRequest request);
    Task<UbicacionDTO?> UpdateAsync(int id, UbicacionRequest request);
}
