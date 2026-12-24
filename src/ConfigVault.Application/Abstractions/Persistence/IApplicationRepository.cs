using ConfigVault.Domain.Entities;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface IApplicationRepository
{
    Task<List<Domain.Entities.Application>> GetAllAsync(CancellationToken ct = default);
    Task<Dictionary<int, string>> GetCodeLookupAsync(CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    Task<Domain.Entities.Application?> GetByIdAsync(int applicationId, CancellationToken ct = default);
    Task<Domain.Entities.Application?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<ApplicationKey?> GetActiveKeyAsync(int applicationId, CancellationToken ct = default);
    Task<ApplicationKey?> GetKeyByIdAsync(int applicationKeyId, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    void Add(Domain.Entities.Application application);
    void AddKey(ApplicationKey key);
}
