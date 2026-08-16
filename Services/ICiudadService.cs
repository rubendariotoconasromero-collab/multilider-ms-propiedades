using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface ICiudadService
{
    Task<PagedResult<CiudadDTO>> GetPagedAsync(string? search, int page, int perPage);
    Task<List<CiudadDTO>> GetAllAsync();
    Task<CiudadDTO?> GetByIdAsync(int id);
    Task<CiudadDTO> CreateAsync(CiudadRequest request);
    Task<CiudadDTO?> UpdateAsync(int id, CiudadRequest request);
    Task<bool> ToggleEstadoAsync(int id);
}
