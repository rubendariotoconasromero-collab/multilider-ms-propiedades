using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/ciudades")]
[ApiController]
[Authorize(Policy="acceso_ciudades")]
public class CiudadController(ICiudadService service) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery(Name = "per_page")] int perPage = 10)
        => Ok(await service.GetPagedAsync(search, page, perPage));

    [HttpGet("{id}")]
    [HttpHead("{id}")]
    public async Task<IActionResult> Show(int id)
    {
        var ciudad = await service.GetByIdAsync(id);
        return ciudad is null ? NotFound() : Ok(ciudad);
    }

    [HttpPost]
    public async Task<IActionResult> Store([FromBody] CiudadRequest request)
    {
        var ciudad = await service.CreateAsync(request);
        return CreatedAtAction(nameof(Show), new { id = ciudad.Id }, new { message = "Ciudad creada correctamente", data = ciudad });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] CiudadRequest request)
    {
        var ciudad = await service.UpdateAsync(id, request);
        return ciudad is null ? NotFound() : Ok(new { message = "Ciudad actualizada", data = ciudad });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(int id)
    {
        var ok = await service.ToggleEstadoAsync(id);
        return ok ? Ok(new { message = "Estado actualizado" }) : NotFound();
    }
}
