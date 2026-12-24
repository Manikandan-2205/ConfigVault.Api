using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Applications;
using ConfigVault.Application.Features.Applications.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin/applications")]
[Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class ApplicationsController(IApplicationService applicationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ApplicationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await applicationService.GetAllAsync(ct);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<ApplicationDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateApplicationRequest request, CancellationToken ct)
    {
        var result = await applicationService.CreateAsync(request, ct);
        return result.ToActionResult(this, "Application created.", StatusCodes.Status201Created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<ApplicationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateApplicationRequest request, CancellationToken ct)
    {
        var result = await applicationService.UpdateAsync(id, request, ct);
        return result.ToActionResult(this, "Application updated.");
    }

    [HttpPost("{id:int}/rotate-key")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<ApplicationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RotateKey(int id, CancellationToken ct)
    {
        var result = await applicationService.RotateKeyAsync(id, ct);
        return result.ToActionResult(this, "Application data key rotated.");
    }
}
