using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Settings;
using ConfigVault.Application.Features.Settings.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin/settings")]
[Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class SettingsController(ISettingService settingService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SettingSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] int? applicationId,
        [FromQuery] int? environmentId,
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var result = await settingService.SearchAsync(applicationId, environmentId, search, includeInactive, ct);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SettingSummaryDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateSettingRequest request, CancellationToken ct)
    {
        var result = await settingService.CreateAsync(request, ct);
        return result.ToActionResult(this, "Setting created.", StatusCodes.Status201Created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<SettingSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSettingRequest request, CancellationToken ct)
    {
        var result = await settingService.UpdateAsync(id, request, ct);
        return result.ToActionResult(this, "Setting updated.");
    }

    [HttpPost("{id:int}/reveal")]
    [ProducesResponseType(typeof(ApiResponse<SettingRevealDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reveal(int id, [FromQuery] int? version, CancellationToken ct)
    {
        var result = await settingService.RevealAsync(id, version, ct);
        return result.ToActionResult(this, "Value revealed (audited).");
    }

    [HttpGet("{id:int}/history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SettingVersionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> History(int id, CancellationToken ct)
    {
        var result = await settingService.GetHistoryAsync(id, ct);
        return result.ToActionResult(this);
    }

    [HttpPost("{id:int}/rollback")]
    [ProducesResponseType(typeof(ApiResponse<SettingSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Rollback(int id, [FromBody] RollbackSettingRequest request, CancellationToken ct)
    {
        var result = await settingService.RollbackAsync(id, request, ct);
        return result.ToActionResult(this, "Setting rolled back to a new version.");
    }
}
