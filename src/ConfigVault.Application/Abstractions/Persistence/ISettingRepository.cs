using ConfigVault.Domain.Entities;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface ISettingRepository
{
    Task<List<SettingCurrentValueRow>> GetCurrentValuesForAppEnvAsync(
        int applicationId,
        int environmentId,
        bool clientVisibleOnly,
        string? prefix,
        CancellationToken ct = default);

    Task<SettingCurrentValueRow?> GetCurrentValueByKeyAsync(
        int applicationId,
        int environmentId,
        string keyName,
        bool clientVisibleOnly,
        CancellationToken ct = default);

    Task<List<Setting>> SearchAsync(
        int? applicationId,
        int? environmentId,
        string? search,
        bool includeInactive,
        CancellationToken ct = default);

    Task<Setting?> GetByIdWithDetailsAsync(int settingId, CancellationToken ct = default);
    Task<bool> KeyExistsAsync(int applicationId, int environmentId, string keyName, CancellationToken ct = default);
    Task<SettingValue?> GetVersionAsync(int settingId, int version, CancellationToken ct = default);
    Task<List<SettingValue>> GetHistoryAsync(int settingId, CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    void Add(Setting setting);
    void AddValue(SettingValue value);
}
