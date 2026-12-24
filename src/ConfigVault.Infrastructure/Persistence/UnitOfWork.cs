using ConfigVault.Application.Abstractions.Persistence;

namespace ConfigVault.Infrastructure.Persistence;

internal sealed class UnitOfWork(ConfigVaultDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
