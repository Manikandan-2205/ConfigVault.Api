using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Common.Models;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Audit.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class AuditController(IAuditService auditService) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
    {
        var result = await auditService.GetDashboardAsync(ct);
        return result.ToActionResult(this);
    }

    [HttpGet("audit")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Query(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string? actorName,
        [FromQuery] string? action,
        [FromQuery] int? applicationId,
        [FromQuery] bool? success,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var request = new AuditQueryRequest(fromUtc, toUtc, actorName, action, applicationId, success, page, pageSize);
        var result = await auditService.QueryAsync(request, ct);
        return result.ToActionResult(this);
    }
}
