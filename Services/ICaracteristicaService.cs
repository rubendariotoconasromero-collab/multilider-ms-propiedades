using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface ICaracteristicaService
{
    Task<PagedResult<CaracteristicaDTO>> GetPagedAsync(string? search, string? tipo, int page, int perPage);
    Task<List<CaracteristicaDTO>> GetAllAsync();
    Task<CaracteristicaDTO?> GetByIdAsync(int id);
    Task<CaracteristicaDTO> CreateAsync(CaracteristicaRequest request);
    Task<CaracteristicaDTO?> UpdateAsync(int id, CaracteristicaRequest request);
    Task<bool> ToggleEstadoAsync(int id);
}
