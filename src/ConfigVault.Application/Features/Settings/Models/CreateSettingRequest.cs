namespace ConfigVault.Application.Features.Settings.Models;

public sealed record CreateSettingRequest(
    int ApplicationId,
    int EnvironmentId,
    string KeyName,
    string Value,
    string? Description,
    string ValueType = "string",
    bool IsSecret = true,
    bool IsClientVisible = false,
    string? ChangeNote = null);
