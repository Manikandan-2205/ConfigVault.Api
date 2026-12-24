using ConfigVault.Application.Features.Applications.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Applications;

public interface IApplicationService
{
    Task<Result<IReadOnlyList<ApplicationDto>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<IReadOnlyList<EnvironmentDto>>> GetEnvironmentsAsync(CancellationToken ct = default);
    Task<Result<ApplicationDto>> CreateAsync(CreateApplicationRequest request, CancellationToken ct = default);
    Task<Result<ApplicationDto>> UpdateAsync(int applicationId, UpdateApplicationRequest request, CancellationToken ct = default);
    Task<Result<ApplicationDto>> RotateKeyAsync(int applicationId, CancellationToken ct = default);
}
