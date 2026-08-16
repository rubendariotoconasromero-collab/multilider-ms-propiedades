using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface IDistritoService
{
    Task<PagedResult<DistritoDTO>> GetPagedAsync(string? search, int? ciudadId, int page, int perPage);
    Task<List<DistritoDTO>> GetByCiudadAsync(int ciudadId);
    Task<DistritoDTO?> GetByIdAsync(int id);
    Task<DistritoDTO> CreateAsync(DistritoRequest request);
    Task<DistritoDTO?> UpdateAsync(int id, DistritoRequest request);
    Task<bool> ToggleEstadoAsync(int id);
}
