using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class ApiClientRepository(ConfigVaultDbContext db) : IApiClientRepository
{
    public Task<List<ApiClient>> GetAllAsync(int? applicationId, int? environmentId, CancellationToken ct = default)
    {
        var query = db.ApiClients
            .AsNoTracking()
            .Include(c => c.Application)
            .Include(c => c.Environment)
            .AsQueryable();

        if (applicationId.HasValue) query = query.Where(c => c.ApplicationId == applicationId.Value);
        if (environmentId.HasValue) query = query.Where(c => c.EnvironmentId == environmentId.Value);

        return query.OrderBy(c => c.ClientId).ToListAsync(ct);
    }

    public Task<ApiClient?> GetByIdAsync(int apiClientId, CancellationToken ct = default) =>
        db.ApiClients
            .Include(c => c.Application)
            .Include(c => c.Environment)
            .FirstOrDefaultAsync(c => c.ApiClientId == apiClientId, ct);

    public Task<ApiClient?> GetByClientIdAsync(string clientId, CancellationToken ct = default) =>
        db.ApiClients
            .Include(c => c.Application)
            .Include(c => c.Environment)
            .FirstOrDefaultAsync(c => c.ClientId == clientId, ct);

    public Task<bool> ClientIdExistsAsync(string clientId, CancellationToken ct = default) =>
        db.ApiClients.AnyAsync(c => c.ClientId == clientId, ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        db.ApiClients.CountAsync(c => c.IsActive, ct);

    public void Add(ApiClient client) => db.ApiClients.Add(client);
}
