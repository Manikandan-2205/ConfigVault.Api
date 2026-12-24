using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Configuration;
using ConfigVault.Application.Features.Configuration.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

/// <summary>
/// Runtime config read API for client apps and Windows desktop apps.
/// Scope (ApplicationId and EnvironmentId) comes ONLY from the validated JWT claims.
/// </summary>
[ApiController]
[Route("api/v1/config")]
[Authorize(Policy = AuthorizationExtensions.AppConfigPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class ConfigController(IConfigReadService configReadService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ConfigValueDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMany([FromQuery] string? prefix, CancellationToken ct)
    {
        var result = await configReadService.GetManyAsync(prefix, ct);
        return result.ToActionResult(this);
    }

    [HttpGet("{*key}")]
    [ProducesResponseType(typeof(ApiResponse<ConfigValueDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSingle(string key, CancellationToken ct)
    {
        var decodedKey = Uri.UnescapeDataString(key);
        var result = await configReadService.GetSingleAsync(decodedKey, ct);
        return result.ToActionResult(this);
    }
}
