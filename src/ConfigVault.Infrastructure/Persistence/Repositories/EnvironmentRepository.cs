using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class EnvironmentRepository(ConfigVaultDbContext db) : IEnvironmentRepository
{
    public Task<List<EnvironmentEntity>> GetAllAsync(CancellationToken ct = default) =>
        db.Environments.AsNoTracking().OrderBy(e => e.SortOrder).ThenBy(e => e.Name).ToListAsync(ct);

    public Task<EnvironmentEntity?> GetByIdAsync(int environmentId, CancellationToken ct = default) =>
        db.Environments.FirstOrDefaultAsync(e => e.EnvironmentId == environmentId, ct);

    public Task<EnvironmentEntity?> GetByNameAsync(string name, CancellationToken ct = default) =>
        db.Environments.FirstOrDefaultAsync(e => e.Name == name, ct);
}
