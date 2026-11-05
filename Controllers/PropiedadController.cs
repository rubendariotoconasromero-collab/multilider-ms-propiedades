using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.DTOs;
using MSMultilider.Propiedades.Services;
using MSMultilider.Propiedades.Infrastructure;

namespace MSMultilider.Propiedades.Controllers;

[Route("api/propiedades")]
[ApiController]
[Authorize(Policy="acceso_propiedades")]
public class PropiedadController(IPropiedadService service, IImagenPropiedadService imagenService) : ControllerBase
{
    [HttpGet]
    [HttpHead]
    public async Task<IActionResult> Index(
        [FromQuery] string? search,
        [FromQuery(Name = "ciudad_id")] int? ciudadId,
        [FromQuery(Name = "distrito_id")] int? distritoId,
        [FromQuery] int page = 1,
        [FromQuery(Name = "per_page")] int perPage = 10)
        => Ok(await service.GetAllAsync(search, ciudadId, distritoId, page, perPage));

    [HttpGet("{id}")]
    [HttpHead("{id}")]
    public async Task<IActionResult> Show(int id)
    {
        var p = await service.GetByIdAsync(id);
        if(p is not null)Response.Headers.ETag="\""+p.Version+"\"";
        return p is null ? NotFound() : Ok(p);
    }

    [HttpPost]
    public async Task<IActionResult> Store([FromBody] PropiedadRequest request)
    {
        var p = await service.CreateAsync(request);
        Response.Headers.ETag="\""+p.Version+"\"";
        return CreatedAtAction(nameof(Show), new { id = p.Id }, new { message = "Propiedad registrada correctamente", data = p });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] PropiedadRequest request)
    {
        var p = await service.UpdateAsync(id, request);
        if(p is not null) Response.Headers.ETag="\""+p.Version+"\"";
        return p is null ? NotFound() : Ok(new { message = "Propiedad actualizada", data = p });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Destroy(int id)
    {
        var ok = await service.ToggleActivoAsync(id);
        return ok ? Ok(new { message = "Estado de propiedad actualizado", activo=(await service.GetByIdAsync(id))!.Activo }) : NotFound();
    }

    [HttpPost("{id}/caracteristicas/sync")]
    public async Task<IActionResult> SyncCaracteristicas(int id, [FromBody] SyncCaracteristicasRequest request)
    {
        var p = await service.SyncCaracteristicasAsync(id, request.CaracteristicaIds);
        return p is null ? NotFound() : Ok(new { message = "Características sincronizadas correctamente", data = p });
    }

    [HttpPost("{id}/imagenes"),RequestSizeLimit(20*1024*1024+65536)]
    public async Task<IActionResult> UploadImagenes(int id)
    {
        var imagenes=(await Request.ReadFormAsync()).Files;
        if (imagenes.Count == 0)
            return BadRequest(new { message = "No se proporcionaron archivos." });

        var lista = await imagenService.UploadManyAsync(id, imagenes);
        return Ok(new { message = "Imágenes subidas correctamente", data = lista });
    }

    [HttpDelete("imagenes/{imagenId}")]
    public async Task<IActionResult> DeleteImagen(int imagenId)
    {
        var ok = await imagenService.DeleteAsync(imagenId);
        return ok ? Ok(new { message = "Imagen eliminada" }) : NotFound();
    }

    [HttpPatch("imagenes/{imagenId}/principal")]
    public async Task<IActionResult> SetPrincipal(int imagenId)
    {
        var ok = await imagenService.SetPrincipalAsync(imagenId);
        return ok ? Ok(new { message = "Imagen principal actualizada" }) : NotFound();
    }
}
