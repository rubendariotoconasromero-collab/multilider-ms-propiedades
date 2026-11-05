using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/caracteristicas")]
[ApiController]
[Authorize(Policy="acceso_caracteristicas")]
public class CaracteristicaController(ICaracteristicaService service) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery] string? tipo,
        [FromQuery] int page = 1,
        [FromQuery(Name = "per_page")] int perPage = 10)
        => Ok(await service.GetPagedAsync(search, tipo, page, perPage));

    [HttpGet("{id}")]
    [HttpHead("{id}")]
    public async Task<IActionResult> Show(int id)
    {
        var c = await service.GetByIdAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<IActionResult> Store([FromBody] CaracteristicaRequest request)
    {
        var c = await service.CreateAsync(request);
        return CreatedAtAction(nameof(Show), new { id = c.Id }, new { message = "Característica creada", data = c });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] CaracteristicaRequest request)
    {
        var c = await service.UpdateAsync(id, request);
        return c is null ? NotFound() : Ok(new { message = "Característica actualizada", data = c });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(int id)
    {
        var ok = await service.ToggleEstadoAsync(id);
        return ok ? Ok(new { message = "Estado actualizado" }) : NotFound();
    }
}
