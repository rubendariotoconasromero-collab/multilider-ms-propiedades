using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.Security;
using MSMultilider.Propiedades.Services;

namespace MSMultilider.Propiedades.Controllers;

[ApiController, Route("internal/catalogo/v1"), Authorize(Policy = "acceso_ventas"), ServiceFilter(typeof(ComercialCaller))]
public sealed class ReservationController(ReservationService service) : ControllerBase
{
    [HttpPost("propiedades/{id:int}/reservas")]
    public async Task<IActionResult> Reserve(int id, ReserveRequest request, CancellationToken ct) => Ok(await service.Reserve(id, request, User, ct));
    [HttpGet("operaciones/{id:guid}/reserva")]
    [HttpHead("operaciones/{id:guid}/reserva")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Ok(await service.Get(id, User, ct));
    [HttpGet("comandos/{id:guid}")]
    [HttpHead("comandos/{id:guid}")]
    public async Task<IActionResult> Command(Guid id, CancellationToken ct) => Ok(await service.Command(id, User, ct));
    [HttpPost("reservas/{id:guid}/renovar")]
    public async Task<IActionResult> Renew(Guid id, ReservationRequest request, CancellationToken ct) => Ok(await service.Change(id, "renovar", request, User, ct));
    [HttpPost("reservas/{id:guid}/confirmar")]
    public async Task<IActionResult> Confirm(Guid id, ReservationRequest request, CancellationToken ct) => Ok(await service.Change(id, "confirmar", request, User, ct));
    [HttpPost("reservas/{id:guid}/liberar")]
    public async Task<IActionResult> Release(Guid id, ReservationRequest request, CancellationToken ct) => Ok(await service.Change(id, "liberar", request, User, ct));
}
