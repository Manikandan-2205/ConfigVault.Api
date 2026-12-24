namespace ConfigVault.Application.Features.Auth.Models;

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
