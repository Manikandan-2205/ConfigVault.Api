using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class SettingRepository(ConfigVaultDbContext db) : ISettingRepository
{
    public Task<List<SettingCurrentValueRow>> GetCurrentValuesForAppEnvAsync(
        int applicationId,
        int environmentId,
        bool clientVisibleOnly,
        string? prefix,
        CancellationToken ct = default)
    {
        var query =
            from s in db.Settings.AsNoTracking()
            join v in db.SettingValues.AsNoTracking()
                on new { s.SettingId, Version = s.CurrentVersion } equals new { v.SettingId, v.Version }
            join k in db.ApplicationKeys.AsNoTracking()
                on v.ApplicationKeyId equals k.ApplicationKeyId
            where s.ApplicationId == applicationId && s.EnvironmentId == environmentId && s.IsActive
            select new { s, v, k };

        if (clientVisibleOnly) query = query.Where(x => x.s.IsClientVisible);
        if (!string.IsNullOrWhiteSpace(prefix)) query = query.Where(x => x.s.KeyName.StartsWith(prefix));

        return query
            .OrderBy(x => x.s.KeyName)
            .Select(x => new SettingCurrentValueRow(
                x.s.SettingId,
                x.s.ApplicationId,
                x.s.EnvironmentId,
                x.s.KeyName,
                x.s.ValueType,
                x.v.Version,
                x.v.CipherValue,
                x.v.Nonce,
                x.v.AuthTag,
                x.v.ApplicationKeyId,
                x.k.WrappedKey,
                x.k.CertThumbprint))
            .ToListAsync(ct);
    }

    public Task<SettingCurrentValueRow?> GetCurrentValueByKeyAsync(
        int applicationId,
        int environmentId,
        string keyName,
        bool clientVisibleOnly,
        CancellationToken ct = default)
    {
        var query =
            from s in db.Settings.AsNoTracking()
            join v in db.SettingValues.AsNoTracking()
                on new { s.SettingId, Version = s.CurrentVersion } equals new { v.SettingId, v.Version }
            join k in db.ApplicationKeys.AsNoTracking()
                on v.ApplicationKeyId equals k.ApplicationKeyId
            where s.ApplicationId == applicationId && s.EnvironmentId == environmentId && s.KeyName == keyName && s.IsActive
            select new { s, v, k };

        if (clientVisibleOnly) query = query.Where(x => x.s.IsClientVisible);

        return query
            .Select(x => new SettingCurrentValueRow(
                x.s.SettingId,
                x.s.ApplicationId,
                x.s.EnvironmentId,
                x.s.KeyName,
                x.s.ValueType,
                x.v.Version,
                x.v.CipherValue,
                x.v.Nonce,
                x.v.AuthTag,
                x.v.ApplicationKeyId,
                x.k.WrappedKey,
                x.k.CertThumbprint))
            .FirstOrDefaultAsync(ct);
    }

    public Task<List<Setting>> SearchAsync(
        int? applicationId,
        int? environmentId,
        string? search,
        bool includeInactive,
        CancellationToken ct = default)
    {
        var query = db.Settings
            .AsNoTracking()
            .Include(s => s.Application)
            .Include(s => s.Environment)
            .AsQueryable();

        if (applicationId.HasValue) query = query.Where(s => s.ApplicationId == applicationId.Value);
        if (environmentId.HasValue) query = query.Where(s => s.EnvironmentId == environmentId.Value);
        if (!includeInactive) query = query.Where(s => s.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(s => s.KeyName.Contains(search) || (s.Description != null && s.Description.Contains(search)));
        }

        return query
            .OrderBy(s => s.Application.Code)
            .ThenBy(s => s.Environment.SortOrder)
            .ThenBy(s => s.KeyName)
            .ToListAsync(ct);
    }

    public Task<Setting?> GetByIdWithDetailsAsync(int settingId, CancellationToken ct = default) =>
        db.Settings
            .Include(s => s.Application)
            .Include(s => s.Environment)
            .FirstOrDefaultAsync(s => s.SettingId == settingId, ct);

    public Task<bool> KeyExistsAsync(int applicationId, int environmentId, string keyName, CancellationToken ct = default) =>
        db.Settings.AnyAsync(s => s.ApplicationId == applicationId && s.EnvironmentId == environmentId && s.KeyName == keyName, ct);

    public Task<SettingValue?> GetVersionAsync(int settingId, int version, CancellationToken ct = default) =>
        db.SettingValues
            .AsNoTracking()
            .Include(v => v.ApplicationKey)
            .FirstOrDefaultAsync(v => v.SettingId == settingId && v.Version == version, ct);

    public Task<List<SettingValue>> GetHistoryAsync(int settingId, CancellationToken ct = default) =>
        db.SettingValues
            .AsNoTracking()
            .Include(v => v.CreatedByUser)
            .Where(v => v.SettingId == settingId)
            .OrderByDescending(v => v.Version)
            .ToListAsync(ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        db.Settings.CountAsync(s => s.IsActive, ct);

    public void Add(Setting setting) => db.Settings.Add(setting);

    public void AddValue(SettingValue value) => db.SettingValues.Add(value);
}
