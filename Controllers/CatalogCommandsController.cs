using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Infrastructure;

namespace MSMultilider.Propiedades.Controllers;

[ApiController, Route("api/catalogo/operaciones"), Authorize]
public sealed class CatalogCommandsController(ContextDatabase db) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [HttpHead("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var row = await db.CatalogCommands.FindAsync(CatalogProtocol.Key(CatalogProtocol.Owner(User), id));
        if (row is null) return NotFound();
        if (!User.HasClaim("permission", row.RequiredPermission)) return Forbid();
        return Ok(new { command_id = id, status = row.Status, result = JsonSerializer.Deserialize<JsonElement>(row.Result), etag = row.ETag });
    }
}
