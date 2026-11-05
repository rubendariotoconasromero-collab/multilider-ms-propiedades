using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/sectores-urbanos")]
[ApiController]
[Authorize(Policy="acceso_zonas")]
public class SectorUrbanoController(ISectorUrbanoService service) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery(Name = "distrito_id")] int? distritoId,
        [FromQuery] int page = 1,
        [FromQuery(Name = "per_page")] int perPage = 10)
        => Ok(await service.GetPagedAsync(search, distritoId, page, perPage));

    [HttpGet("por-distrito/{distritoId}")]
    [HttpHead("por-distrito/{distritoId}")]
    public async Task<IActionResult> PorDistrito(int distritoId)
        => Ok(await service.GetByDistritoAsync(distritoId));

    [HttpGet("{id}")]
    [HttpHead("{id}")]
    public async Task<IActionResult> Show(int id)
    {
        var s = await service.GetByIdAsync(id);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost]
    public async Task<IActionResult> Store([FromBody] SectorUrbanoRequest request)
    {
        var s = await service.CreateAsync(request);
        return CreatedAtAction(nameof(Show), new { id = s.Id }, new { message = "Sector urbano creado", data = s });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] SectorUrbanoRequest request)
    {
        var s = await service.UpdateAsync(id, request);
        return s is null ? NotFound() : Ok(new { message = "Sector urbano actualizado", data = s });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(int id)
    {
        var ok = await service.ToggleEstadoAsync(id);
        return ok ? Ok(new { message = "Estado actualizado" }) : NotFound();
    }
}
