using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface IPropietarioService
{
    Task<PagedResult<PropietarioDTO>> GetAllAsync(string? search, string? tipo, int page, int perPage);
    Task<PropietarioDTO?> GetByIdAsync(int id);
    Task<PropietarioDTO> CreateAsync(PropietarioRequest request);
    Task<PropietarioDTO?> UpdateAsync(int id, PropietarioRequest request);
    Task<bool> ToggleEstadoAsync(int id);
}
