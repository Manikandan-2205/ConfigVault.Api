using ConfigVault.Application.Features.Users.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Users;

public interface IUserService
{
    Task<Result<IReadOnlyList<UserDto>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<Result<UserDto>> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken ct = default);
    Task<Result> UnlockAsync(int userId, CancellationToken ct = default);
    Task<Result> ResetPasswordAsync(int userId, ResetPasswordRequest request, CancellationToken ct = default);
    Task<Result> ResetMfaAsync(int userId, CancellationToken ct = default);
}
