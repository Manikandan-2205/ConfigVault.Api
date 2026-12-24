namespace ConfigVault.Application.Features.Settings.Models;

public sealed record SettingRevealDto(
    int SettingId,
    string KeyName,
    string Value,
    int Version,
    bool IsSecret);
