namespace ConfigVault.Application.Features.Configuration.Models;

/// <summary>
/// Returned to client applications and desktop apps over HTTPS.
/// </summary>
public sealed record ConfigValueDto(
    string Key,
    string Value,
    string ValueType,
    int Version);
