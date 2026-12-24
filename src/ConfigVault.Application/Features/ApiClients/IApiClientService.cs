using ConfigVault.Application.Features.ApiClients.Models;
using FluentResults;

namespace ConfigVault.Application.Features.ApiClients;

public interface IApiClientService
{
    Task<Result<IReadOnlyList<ApiClientDto>>> GetAllAsync(int? applicationId, int? environmentId, CancellationToken ct = default);
    Task<Result<ApiClientCreatedDto>> CreateAsync(CreateApiClientRequest request, CancellationToken ct = default);
    Task<Result<ApiClientDto>> UpdateAsync(int apiClientId, UpdateApiClientRequest request, CancellationToken ct = default);
    Task<Result<ApiClientCreatedDto>> RotateSecretAsync(int apiClientId, CancellationToken ct = default);
}
