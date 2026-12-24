namespace ConfigVault.Application.Features.Settings.Models;

public sealed record UpdateSettingRequest(
    string? Value,
    string? Description,
    string ValueType = "string",
    bool IsSecret = true,
    bool IsClientVisible = false,
    bool IsActive = true,
    string? ChangeNote = null);
