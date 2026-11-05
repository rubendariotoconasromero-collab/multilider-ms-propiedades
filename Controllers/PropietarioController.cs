using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/propietarios")]
[ApiController]
[Authorize(Policy="acceso_propietarios")]
public class PropietarioController(IPropietarioService service) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> Index(
        [FromQuery] string? search, [FromQuery] string? tipo,
        [FromQuery] int page = 1, [FromQuery(Name = "per_page")] int perPage = 10)
        => Ok(await service.GetAllAsync(search, tipo, page, perPage));

    [HttpGet("{id}")]
    [HttpHead("{id}")]
    public async Task<IActionResult> Show(int id)
    {
        var p = await service.GetByIdAsync(id);
        return p is null ? NotFound() : Ok(p);
    }

    [HttpPost]
    public async Task<IActionResult> Store([FromBody] PropietarioRequest request)
    {
        var p = await service.CreateAsync(request);
        return CreatedAtAction(nameof(Show), new { id = p.Id }, new { message = "Propietario registrado con éxito", data = p });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] PropietarioRequest request)
    {
        var p = await service.UpdateAsync(id, request);
        return p is null ? NotFound() : Ok(new { message = "Datos del propietario actualizados", data = p });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(int id)
    {
        var ok = await service.ToggleEstadoAsync(id);
        return ok ? Ok(new { message = "Estado actualizado" }) : NotFound();
    }
}
