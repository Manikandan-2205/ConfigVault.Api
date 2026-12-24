namespace ConfigVault.Application.Features.Settings.Models;

public sealed record SettingVersionDto(
    long SettingValueId,
    int SettingId,
    int Version,
    string? ChangeNote,
    int CreatedByUserId,
    string CreatedByUserName,
    DateTime CreatedAt);
