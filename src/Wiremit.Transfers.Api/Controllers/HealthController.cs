using Microsoft.AspNetCore.Mvc;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Api.Controllers;

[ApiController]
[Route("health")]
[Produces("application/json")]
public sealed class HealthController(IDatabaseHealth database) : ControllerBase
{
    /// <summary>200 {"status":"ok"} when the database answers; 503 when it can't be reached.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (await database.CanConnectAsync(ct))
            return Ok(new { status = "ok" });

        // 503 tells load balancers and docker to stop sending traffic here until the database is back.
        return StatusCode(StatusCodes.Status503ServiceUnavailable,
            new { status = "error", message = "Database is unreachable." });
    }
}