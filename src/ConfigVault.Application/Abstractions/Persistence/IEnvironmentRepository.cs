using ConfigVault.Domain.Entities;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface IEnvironmentRepository
{
    Task<List<EnvironmentEntity>> GetAllAsync(CancellationToken ct = default);
    Task<EnvironmentEntity?> GetByIdAsync(int environmentId, CancellationToken ct = default);
    Task<EnvironmentEntity?> GetByNameAsync(string name, CancellationToken ct = default);
}
