using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/ubicaciones")]
[ApiController]
[Authorize(Policy="acceso_propiedades")]
public class UbicacionController(IUbicacionService service, MSMultilider.Propiedades.Data.ContextDatabase db) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> List()=>Ok(await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(db.Ubicaciones));
    [HttpGet("{id:int}")]
    [HttpHead("{id:int}")]
    public async Task<IActionResult> Get(int id){var row=await db.Ubicaciones.FindAsync(id);return row is null?NotFound():Ok(row);}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id){var row=await db.Ubicaciones.FindAsync(id);if(row is null)return NotFound();db.Ubicaciones.Remove(row);await db.SaveChangesAsync();return Ok(new {message="Ubicación eliminada permanentemente del mapa"});}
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
