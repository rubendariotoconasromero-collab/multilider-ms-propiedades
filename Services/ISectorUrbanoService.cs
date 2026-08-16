using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface ISectorUrbanoService
{
    Task<PagedResult<SectorUrbanoDTO>> GetPagedAsync(string? search, int? distritoId, int page, int perPage);
    Task<List<SectorUrbanoDTO>> GetByDistritoAsync(int distritoId);
    Task<SectorUrbanoDTO?> GetByIdAsync(int id);
    Task<SectorUrbanoDTO> CreateAsync(SectorUrbanoRequest request);
    Task<SectorUrbanoDTO?> UpdateAsync(int id, SectorUrbanoRequest request);
    Task<bool> ToggleEstadoAsync(int id);
}
