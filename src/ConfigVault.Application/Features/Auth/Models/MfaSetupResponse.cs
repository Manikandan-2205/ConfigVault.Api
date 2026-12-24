namespace ConfigVault.Application.Features.Auth.Models;

public sealed record MfaSetupResponse(
    string ManualEntryKey,
    string OtpAuthUri);
