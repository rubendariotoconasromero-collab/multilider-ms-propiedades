using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/ubicaciones")]
[ApiController]
[Authorize(Policy="acceso_propiedades")]
public class UbicacionController(IUbicacionService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Store([FromBody] UbicacionRequest request)
    {
        var u = await service.CreateAsync(request);
        return Ok(new { message = "Ubicación registrada", data = u });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UbicacionRequest request)
    {
        var u = await service.UpdateAsync(id, request);
        return u is null ? NotFound() : Ok(new { message = "Ubicación actualizada", data = u });
    }
}
