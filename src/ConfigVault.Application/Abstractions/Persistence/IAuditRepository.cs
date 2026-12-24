using ConfigVault.Application.Features.Audit.Models;
using ConfigVault.Domain.Entities;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface IAuditRepository
{
    Task<(List<AuditLog> Items, int TotalCount)> QueryAsync(AuditQueryRequest query, CancellationToken ct = default);
    Task<List<AuditLog>> GetRecentAsync(int count, CancellationToken ct = default);
    Task<int> CountFailedSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
    void Add(AuditLog log);
}
