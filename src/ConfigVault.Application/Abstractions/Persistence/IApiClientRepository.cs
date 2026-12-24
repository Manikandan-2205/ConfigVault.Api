using ConfigVault.Domain.Entities;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface IApiClientRepository
{
    Task<List<ApiClient>> GetAllAsync(int? applicationId, int? environmentId, CancellationToken ct = default);
    Task<ApiClient?> GetByIdAsync(int apiClientId, CancellationToken ct = default);
    Task<ApiClient?> GetByClientIdAsync(string clientId, CancellationToken ct = default);
    Task<bool> ClientIdExistsAsync(string clientId, CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    void Add(ApiClient client);
}
