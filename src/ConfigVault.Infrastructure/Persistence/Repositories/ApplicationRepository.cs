using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class ApplicationRepository(ConfigVaultDbContext db) : IApplicationRepository
{
    public Task<List<Domain.Entities.Application>> GetAllAsync(CancellationToken ct = default) =>
        db.Applications.AsNoTracking().Include(a => a.Keys).OrderBy(a => a.Code).ToListAsync(ct);

    public Task<Dictionary<int, string>> GetCodeLookupAsync(CancellationToken ct = default) =>
        db.Applications.AsNoTracking().ToDictionaryAsync(a => a.ApplicationId, a => a.Code, ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        db.Applications.CountAsync(a => a.IsActive, ct);

    public Task<Domain.Entities.Application?> GetByIdAsync(int applicationId, CancellationToken ct = default) =>
        db.Applications.Include(a => a.Keys).FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct);

    public Task<Domain.Entities.Application?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        db.Applications.Include(a => a.Keys).FirstOrDefaultAsync(a => a.Code == code, ct);

    public Task<ApplicationKey?> GetActiveKeyAsync(int applicationId, CancellationToken ct = default) =>
        db.ApplicationKeys
            .Where(k => k.ApplicationId == applicationId && k.IsActive)
            .OrderByDescending(k => k.KeyVersion)
            .FirstOrDefaultAsync(ct);

    public Task<ApplicationKey?> GetKeyByIdAsync(int applicationKeyId, CancellationToken ct = default) =>
        db.ApplicationKeys.FirstOrDefaultAsync(k => k.ApplicationKeyId == applicationKeyId, ct);

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) =>
        db.Applications.AnyAsync(a => a.Code == code, ct);

    public void Add(Domain.Entities.Application application) => db.Applications.Add(application);

    public void AddKey(ApplicationKey key) => db.ApplicationKeys.Add(key);
}
