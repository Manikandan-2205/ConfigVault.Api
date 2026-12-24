using ConfigVault.Api.Middleware;
using ConfigVault.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<HealthStatusDto>), StatusCodes.Status200OK)]
    public IActionResult Check()
    {
        var traceId = HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                      ?? HttpContext.TraceIdentifier;
        return Ok(ApiResponse<HealthStatusDto>.Ok(new HealthStatusDto("healthy"), "ConfigVault API is running.", traceId: traceId));
    }
}
