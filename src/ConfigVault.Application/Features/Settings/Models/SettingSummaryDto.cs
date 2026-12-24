namespace ConfigVault.Application.Features.Settings.Models;

/// <summary>
/// Returned to the Admin UI list screen. Plaintext values are never included here.
/// </summary>
public sealed record SettingSummaryDto(
    int SettingId,
    int ApplicationId,
    string ApplicationCode,
    int EnvironmentId,
    string EnvironmentName,
    string KeyName,
    string? Description,
    string ValueType,
    bool IsSecret,
    bool IsClientVisible,
    int CurrentVersion,
    bool IsActive,
    DateTime UpdatedAt,
    string DisplayValue);
