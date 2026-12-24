namespace ConfigVault.Application.Features.Auth.Models;

public sealed record AdminLoginRequest(
    string UserName,
    string Password);
