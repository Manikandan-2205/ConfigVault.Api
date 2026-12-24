namespace ConfigVault.Application.Features.Auth.Models;

public sealed record WindowsAuthRequest(
    string ApplicationCode,
    string EnvironmentName);
