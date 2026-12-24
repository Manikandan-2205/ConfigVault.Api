using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Applications;
using ConfigVault.Application.Features.Applications.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin/environments")]
[Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class EnvironmentsController(IApplicationService applicationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EnvironmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await applicationService.GetEnvironmentsAsync(ct);
        return result.ToActionResult(this);
    }
}
