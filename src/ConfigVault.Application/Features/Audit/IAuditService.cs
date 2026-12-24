using ConfigVault.Application.Common.Models;
using ConfigVault.Application.Features.Audit.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Audit;

public interface IAuditService
{
    Task LogAsync(
        string action,
        bool success,
        int? applicationId = null,
        int? environmentId = null,
        string? target = null,
        string? details = null,
        string? actorTypeOverride = null,
        string? actorNameOverride = null,
        CancellationToken ct = default);

    Task<Result<PagedResult<AuditLogDto>>> QueryAsync(AuditQueryRequest query, CancellationToken ct = default);
    Task<Result<DashboardSummaryDto>> GetDashboardAsync(CancellationToken ct = default);
}
