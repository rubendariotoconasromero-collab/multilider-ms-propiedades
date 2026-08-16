using MSMultilider.Propiedades.DTOs;

namespace MSMultilider.Propiedades.Services;

public interface IPropiedadService
{
    Task<PagedResult<PropiedadDTO>> GetAllAsync(string? search, int? ciudadId, int? distritoId, int page, int perPage);
    Task<PropiedadDTO?> GetByIdAsync(int id);
    Task<PropiedadDTO> CreateAsync(PropiedadRequest request);
    Task<PropiedadDTO?> UpdateAsync(int id, PropiedadRequest request);
    Task<bool> ToggleActivoAsync(int id);
    Task<PropiedadDTO?> SyncCaracteristicasAsync(int id, List<int> caracteristicaIds);
    Task<string> SiguienteCodigoAsync();
}
