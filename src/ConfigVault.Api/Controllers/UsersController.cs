using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Users;
using ConfigVault.Application.Features.Users.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await userService.GetAllAsync(ct);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var result = await userService.CreateAsync(request, ct);
        return result.ToActionResult(this, "User created.", StatusCodes.Status201Created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var result = await userService.UpdateAsync(id, request, ct);
        return result.ToActionResult(this, "User updated.");
    }

    [HttpPost("{id:int}/unlock")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Unlock(int id, CancellationToken ct)
    {
        var result = await userService.UnlockAsync(id, ct);
        return result.ToActionResult(this, "User unlocked.");
    }

    [HttpPost("{id:int}/reset-password")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await userService.ResetPasswordAsync(id, request, ct);
        return result.ToActionResult(this, "Password reset.");
    }

    [HttpPost("{id:int}/reset-mfa")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetMfa(int id, CancellationToken ct)
    {
        var result = await userService.ResetMfaAsync(id, ct);
        return result.ToActionResult(this, "User MFA reset.");
    }
}
