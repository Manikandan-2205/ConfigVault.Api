using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Features.Audit.Models;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class AuditRepository(ConfigVaultDbContext db) : IAuditRepository
{
    public async Task<(List<AuditLog> Items, int TotalCount)> QueryAsync(AuditQueryRequest query, CancellationToken ct = default)
    {
        var q = db.AuditLogs.AsNoTracking().AsQueryable();

        if (query.FromUtc.HasValue) q = q.Where(a => a.OccurredAt >= query.FromUtc.Value);
        if (query.ToUtc.HasValue) q = q.Where(a => a.OccurredAt <= query.ToUtc.Value);
        if (!string.IsNullOrWhiteSpace(query.ActorName)) q = q.Where(a => a.ActorName.Contains(query.ActorName.Trim()));
        if (!string.IsNullOrWhiteSpace(query.Action)) q = q.Where(a => a.Action == query.Action.Trim());
        if (query.ApplicationId.HasValue) q = q.Where(a => a.ApplicationId == query.ApplicationId.Value);
        if (query.Success.HasValue) q = q.Where(a => a.Success == query.Success.Value);

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.AuditId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<List<AuditLog>> GetRecentAsync(int count, CancellationToken ct = default) =>
        db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.AuditId)
            .Take(count)
            .ToListAsync(ct);

    public Task<int> CountFailedSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        db.AuditLogs.CountAsync(a => !a.Success && a.OccurredAt >= sinceUtc, ct);

    public void Add(AuditLog log) => db.AuditLogs.Add(log);
}
