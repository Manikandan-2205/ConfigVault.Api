using ConfigVault.Application.Features.Auth.Models;
using ConfigVault.Application.Features.Users.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Auth;

public interface IAuthService
{
    Task<Result<TokenResponse>> IssueAppTokenAsync(AppTokenRequest request, string? verifiedClientCertThumbprint, CancellationToken ct = default);
    Task<Result<TokenResponse>> IssueWindowsTokenAsync(WindowsAuthRequest request, string? verifiedWindowsSid, string? verifiedWindowsName, CancellationToken ct = default);
    Task<Result<AdminLoginResponse>> AdminLoginAsync(AdminLoginRequest request, CancellationToken ct = default);
    Task<Result<TokenResponse>> VerifyMfaAsync(MfaVerifyRequest request, CancellationToken ct = default);
    Task<Result<MfaSetupResponse>> SetupMfaAsync(CancellationToken ct = default);
    Task<Result> ConfirmMfaAsync(MfaConfirmRequest request, CancellationToken ct = default);
    Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);
    Task<Result<CurrentProfileDto>> GetProfileAsync(CancellationToken ct = default);
}
