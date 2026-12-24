using System.Security.Cryptography;
using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Configuration.Models;
using ConfigVault.Domain.Enums;
using ConfigVault.Domain.Security;
using FluentResults;

namespace ConfigVault.Application.Features.Configuration;

/// <summary>
/// Runtime config read service for client apps and Windows desktop apps.
/// ApplicationId and EnvironmentId come strictly from validated JWT claims — never from the URL.
/// Uses a single SQL join query returning ONLY current active versions (never historical blobs).
/// </summary>
public sealed class ConfigReadService(
    ISettingRepository settings,
    IApiClientRepository apiClients,
    IEnvelopeEncryptionService encryption,
    ICurrentUserService currentUser,
    IAuditService audit) : IConfigReadService
{
    public async Task<Result<ConfigValueDto>> GetSingleAsync(string keyName, CancellationToken ct = default)
    {
        var scopeResult = await ValidateRuntimeScopeAsync(ct);
        if (scopeResult.IsFailed)
        {
            return scopeResult.ToResult<ConfigValueDto>();
        }

        if (string.IsNullOrWhiteSpace(keyName) || keyName.Length > 200)
        {
            return Result.Fail(AppError.Validation("Invalid setting key name.", "key"));
        }

        var (appId, envId, clientVisibleOnly) = scopeResult.Value;
        var row = await settings.GetCurrentValueByKeyAsync(appId, envId, keyName.Trim(), clientVisibleOnly, ct);
        if (row is null)
        {
            await audit.LogAsync(AuditActions.ConfigReadDenied, false, appId, envId, keyName, "Key not found or not visible", ct: ct);
            return Result.Fail(AppError.NotFound($"Configuration key '{keyName}' was not found."));
        }

        var dataKey = encryption.UnwrapKey(row.WrappedKey, row.CertThumbprint);
        string decrypted;
        try
        {
            var context = ValueCrypto.BuildContext(row.ApplicationId, row.EnvironmentId, row.KeyName, row.Version);
            decrypted = ValueCrypto.Decrypt(dataKey, row.CipherValue, row.Nonce, row.AuthTag, context);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }

        await audit.LogAsync(AuditActions.ConfigRead, true, appId, envId, row.KeyName, $"v{row.Version}", ct: ct);
        return Result.Ok(new ConfigValueDto(row.KeyName, decrypted, row.ValueType, row.Version));
    }

    public async Task<Result<IReadOnlyList<ConfigValueDto>>> GetManyAsync(string? prefix, CancellationToken ct = default)
    {
        var scopeResult = await ValidateRuntimeScopeAsync(ct);
        if (scopeResult.IsFailed)
        {
            return scopeResult.ToResult<IReadOnlyList<ConfigValueDto>>();
        }

        var (appId, envId, clientVisibleOnly) = scopeResult.Value;
        var rows = await settings.GetCurrentValuesForAppEnvAsync(appId, envId, clientVisibleOnly, prefix?.Trim(), ct);

        // Cache unwrapped data keys in-memory ONLY for the duration of this request, then zero them.
        var unwrappedKeys = new Dictionary<int, byte[]>();
        try
        {
            var results = new List<ConfigValueDto>(rows.Count);
            foreach (var row in rows)
            {
                if (!unwrappedKeys.TryGetValue(row.ApplicationKeyId, out var dataKey))
                {
                    dataKey = encryption.UnwrapKey(row.WrappedKey, row.CertThumbprint);
                    unwrappedKeys[row.ApplicationKeyId] = dataKey;
                }

                var context = ValueCrypto.BuildContext(row.ApplicationId, row.EnvironmentId, row.KeyName, row.Version);
                var plain = ValueCrypto.Decrypt(dataKey, row.CipherValue, row.Nonce, row.AuthTag, context);
                results.Add(new ConfigValueDto(row.KeyName, plain, row.ValueType, row.Version));
            }

            var target = string.IsNullOrWhiteSpace(prefix) ? "*" : $"{prefix.Trim()}*";
            await audit.LogAsync(AuditActions.ConfigRead, true, appId, envId, target, $"{results.Count} keys", ct: ct);

            return Result.Ok<IReadOnlyList<ConfigValueDto>>(results);
        }
        finally
        {
            foreach (var keyBytes in unwrappedKeys.Values)
            {
                CryptographicOperations.ZeroMemory(keyBytes);
            }
        }
    }

    private async Task<Result<(int ApplicationId, int EnvironmentId, bool ClientVisibleOnly)>> ValidateRuntimeScopeAsync(CancellationToken ct)
    {
        if (!currentUser.IsAuthenticated || !currentUser.ApplicationId.HasValue || !currentUser.EnvironmentId.HasValue)
        {
            return Result.Fail(AppError.Forbidden("This token is not scoped to an application and environment."));
        }

        var appId = currentUser.ApplicationId.Value;
        var envId = currentUser.EnvironmentId.Value;

        if (currentUser.ApiClientId.HasValue)
        {
            var client = await apiClients.GetByIdAsync(currentUser.ApiClientId.Value, ct);
            if (client is null || !client.IsActive || !client.Application.IsActive)
            {
                await audit.LogAsync(AuditActions.ConfigReadDenied, false, appId, envId, currentUser.ClientId, "Client revoked or inactive", ct: ct);
                return Result.Fail(AppError.Forbidden("Client access has been revoked."));
            }

            if (client.ExpiresAt.HasValue && client.ExpiresAt.Value <= DateTime.UtcNow)
            {
                await audit.LogAsync(AuditActions.ConfigReadDenied, false, appId, envId, currentUser.ClientId, "Client expired", ct: ct);
                return Result.Fail(AppError.Forbidden("Client credentials have expired."));
            }

            if (!IpAllowListMatcher.IsAllowed(client.AllowedIps, currentUser.IpAddress))
            {
                await audit.LogAsync(AuditActions.ConfigReadDenied, false, appId, envId, currentUser.ClientId, "IP address not allowed", ct: ct);
                return Result.Fail(AppError.Forbidden("Client IP address is not permitted.", "IP_NOT_ALLOWED"));
            }
        }

        return Result.Ok((appId, envId, currentUser.IsClientVisibleOnly));
    }
}
