using ConfigVault.Application.Features.Configuration.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Configuration;

public interface IConfigReadService
{
    Task<Result<ConfigValueDto>> GetSingleAsync(string keyName, CancellationToken ct = default);
    Task<Result<IReadOnlyList<ConfigValueDto>>> GetManyAsync(string? prefix, CancellationToken ct = default);
}
