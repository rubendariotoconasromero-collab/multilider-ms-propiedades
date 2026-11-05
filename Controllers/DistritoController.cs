using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/distritos")]
[ApiController]
[Authorize(Policy="acceso_zonas")]
public class DistritoController(IDistritoService service) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery(Name = "ciudad_id")] int? ciudadId,
        [FromQuery] int page = 1,
        [FromQuery(Name = "per_page")] int perPage = 10)
        => Ok(await service.GetPagedAsync(search, ciudadId, page, perPage));

    [HttpGet("por-ciudad/{ciudadId}")]
    [HttpHead("por-ciudad/{ciudadId}")]
    public async Task<IActionResult> PorCiudad(int ciudadId)
        => Ok(await service.GetByCiudadAsync(ciudadId));

    [HttpGet("{id}")]
    [HttpHead("{id}")]
    public async Task<IActionResult> Show(int id)
    {
        var d = await service.GetByIdAsync(id);
        return d is null ? NotFound() : Ok(d);
    }

    [HttpPost]
    public async Task<IActionResult> Store([FromBody] DistritoRequest request)
    {
        var d = await service.CreateAsync(request);
        return CreatedAtAction(nameof(Show), new { id = d.Id }, new { message = "Distrito creado", data = d });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] DistritoRequest request)
    {
        var d = await service.UpdateAsync(id, request);
        return d is null ? NotFound() : Ok(new { message = "Distrito actualizado", data = d });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(int id)
    {
        var ok = await service.ToggleEstadoAsync(id);
        return ok ? Ok(new { message = "Estado actualizado" }) : NotFound();
    }
}
