using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Common.Models;
using ConfigVault.Application.Features.Audit.Models;
using ConfigVault.Domain.Entities;
using FluentResults;

namespace ConfigVault.Application.Features.Audit;

public sealed class AuditService(
    IAuditRepository audits,
    IApplicationRepository applications,
    IEnvironmentRepository environments,
    ISettingRepository settings,
    IApiClientRepository apiClients,
    IUserRepository users,
    IGroupRepository groups,
    ICurrentUserService currentUser,
    IUnitOfWork uow) : IAuditService
{
    public async Task LogAsync(
        string action,
        bool success,
        int? applicationId = null,
        int? environmentId = null,
        string? target = null,
        string? details = null,
        string? actorTypeOverride = null,
        string? actorNameOverride = null,
        CancellationToken ct = default)
    {
        audits.Add(new AuditLog
        {
            OccurredAt = DateTime.UtcNow,
            ActorType = Truncate(actorTypeOverride ?? currentUser.ActorType, 10)!,
            ActorName = Truncate(actorNameOverride ?? currentUser.ActorName, 100)!,
            Action = Truncate(action, 50)!,
            ApplicationId = applicationId,
            EnvironmentId = environmentId,
            Target = Truncate(target, 200),
            Details = Truncate(details, 500),
            IpAddress = Truncate(currentUser.IpAddress, 45),
            CorrelationId = Truncate(currentUser.CorrelationId, 64),
            Success = success
        });

        await uow.SaveChangesAsync(ct);
    }

    public async Task<Result<PagedResult<AuditLogDto>>> QueryAsync(AuditQueryRequest query, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can query the audit log."));
        }

        var (page, pageSize) = PaginationDefaults.Normalize(query.Page, query.PageSize);
        var normalized = query with { Page = page, PageSize = pageSize };

        var (items, total) = await audits.QueryAsync(normalized, ct);
        var appCodes = await applications.GetCodeLookupAsync(ct);
        var envNames = (await environments.GetAllAsync(ct)).ToDictionary(e => e.EnvironmentId, e => e.Name);

        var dtos = items.Select(a => MapDto(a, appCodes, envNames)).ToList();
        return Result.Ok(new PagedResult<AuditLogDto>(dtos, page, pageSize, total));
    }

    public async Task<Result<DashboardSummaryDto>> GetDashboardAsync(CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var appCount = await applications.CountActiveAsync(ct);
        var settingCount = await settings.CountActiveAsync(ct);

        if (!currentUser.IsSystemAdmin)
        {
            return Result.Ok(new DashboardSummaryDto(appCount, settingCount, 0, 0, 0, 0, []));
        }

        var appCodes = await applications.GetCodeLookupAsync(ct);
        var envNames = (await environments.GetAllAsync(ct)).ToDictionary(e => e.EnvironmentId, e => e.Name);
        var clientCount = await apiClients.CountActiveAsync(ct);
        var userCount = await users.CountActiveAsync(ct);
        var groupCount = await groups.CountActiveAsync(ct);
        var failed24h = await audits.CountFailedSinceAsync(DateTime.UtcNow.AddHours(-24), ct);
        var recent = (await audits.GetRecentAsync(10, ct)).Select(a => MapDto(a, appCodes, envNames)).ToList();

        return Result.Ok(new DashboardSummaryDto(
            appCount,
            settingCount,
            clientCount,
            userCount,
            groupCount,
            failed24h,
            recent));
    }

    private static AuditLogDto MapDto(
        AuditLog a,
        Dictionary<int, string> appCodes,
        Dictionary<int, string> envNames) =>
        new(
            a.AuditId,
            a.OccurredAt,
            a.ActorType,
            a.ActorName,
            a.Action,
            a.ApplicationId,
            a.ApplicationId.HasValue && appCodes.TryGetValue(a.ApplicationId.Value, out var code) ? code : null,
            a.EnvironmentId,
            a.EnvironmentId.HasValue && envNames.TryGetValue(a.EnvironmentId.Value, out var env) ? env : null,
            a.Target,
            a.Details,
            a.IpAddress,
            a.CorrelationId,
            a.Success);

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
