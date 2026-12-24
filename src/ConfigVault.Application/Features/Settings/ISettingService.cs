using ConfigVault.Application.Features.Settings.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Settings;

public interface ISettingService
{
    Task<Result<IReadOnlyList<SettingSummaryDto>>> SearchAsync(int? applicationId, int? environmentId, string? search, bool includeInactive, CancellationToken ct = default);
    Task<Result<SettingSummaryDto>> CreateAsync(CreateSettingRequest request, CancellationToken ct = default);
    Task<Result<SettingSummaryDto>> UpdateAsync(int settingId, UpdateSettingRequest request, CancellationToken ct = default);
    Task<Result<SettingRevealDto>> RevealAsync(int settingId, int? version = null, CancellationToken ct = default);
    Task<Result<IReadOnlyList<SettingVersionDto>>> GetHistoryAsync(int settingId, CancellationToken ct = default);
    Task<Result<SettingSummaryDto>> RollbackAsync(int settingId, RollbackSettingRequest request, CancellationToken ct = default);
}
