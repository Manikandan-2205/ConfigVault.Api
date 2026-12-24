namespace ConfigVault.Application.Features.Settings.Models;

public sealed record RollbackSettingRequest(
    int TargetVersion,
    string? ChangeNote = null);
