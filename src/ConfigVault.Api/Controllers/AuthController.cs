using System.Security.Principal;
using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Auth;
using ConfigVault.Application.Features.Auth.Models;
using ConfigVault.Application.Features.Users.Models;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitingExtensions.AuthRateLimitPolicy)]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Issue a short-lived RS256 JWT for a backend application using secret or mTLS client certificate.</summary>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<TokenResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> IssueAppToken([FromBody] AppTokenRequest request, CancellationToken ct)
    {
        // Only trust a verified TLS client certificate from the transport layer — never from JSON body.
        var verifiedThumbprint = HttpContext.Connection.ClientCertificate?.Thumbprint;
        var result = await authService.IssueAppTokenAsync(request, verifiedThumbprint, ct);
        return result.ToActionResult(this, "Token issued.");
    }

    /// <summary>Issue a client-visible-only JWT for a Windows desktop user authenticated via Negotiate/IIS.</summary>
    [HttpPost("windows")]
    [Authorize(AuthenticationSchemes = NegotiateDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(ApiResponse<TokenResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> IssueWindowsToken([FromBody] WindowsAuthRequest request, CancellationToken ct)
    {
        string? sid = null;
        string? name = null;
        if (OperatingSystem.IsWindows() && User.Identity is WindowsIdentity windowsIdentity)
        {
            sid = windowsIdentity.User?.Value;
            name = windowsIdentity.Name;
        }
        var result = await authService.IssueWindowsTokenAsync(request, sid, name, ct);
        return result.ToActionResult(this, "Desktop token issued.");
    }

    /// <summary>Authenticate an Admin UI user with username and password (returns MFA challenge if enabled).</summary>
    [HttpPost("admin/login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AdminLoginResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginRequest request, CancellationToken ct)
    {
        var result = await authService.AdminLoginAsync(request, ct);
        var message = result.IsSuccess && result.Value.MfaRequired
            ? "MFA verification required."
            : "Signed in successfully.";
        return result.ToActionResult(this, message);
    }

    /// <summary>Complete Admin UI login by verifying the 6-digit TOTP code against the MFA challenge token.</summary>
    [HttpPost("admin/mfa/verify")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<TokenResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyMfa([FromBody] MfaVerifyRequest request, CancellationToken ct)
    {
        var result = await authService.VerifyMfaAsync(request, ct);
        return result.ToActionResult(this, "MFA verified.");
    }

    [HttpGet("profile")]
    [Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
    [ProducesResponseType(typeof(ApiResponse<CurrentProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var result = await authService.GetProfileAsync(ct);
        return result.ToActionResult(this);
    }

    [HttpPost("admin/mfa/setup")]
    [Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
    [ProducesResponseType(typeof(ApiResponse<MfaSetupResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetupMfa(CancellationToken ct)
    {
        var result = await authService.SetupMfaAsync(ct);
        return result.ToActionResult(this, "Scan or enter this key in your authenticator app, then confirm.");
    }

    [HttpPost("admin/mfa/confirm")]
    [Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmMfa([FromBody] MfaConfirmRequest request, CancellationToken ct)
    {
        var result = await authService.ConfirmMfaAsync(request, ct);
        return result.ToActionResult(this, "MFA enabled successfully.");
    }

    [HttpPost("admin/change-password")]
    [Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var result = await authService.ChangePasswordAsync(request, ct);
        return result.ToActionResult(this, "Password changed successfully.");
    }
}
