using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Features.ApiClients.Models;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using FluentResults;
using FluentValidation;

namespace ConfigVault.Application.Features.ApiClients;

public sealed class ApiClientService(
    IApiClientRepository apiClients,
    IApplicationRepository applications,
    IEnvironmentRepository environments,
    ISecretHasher secretHasher,
    ICurrentUserService currentUser,
    IAuditService audit,
    IUnitOfWork uow,
    IValidator<CreateApiClientRequest> createValidator,
    IValidator<UpdateApiClientRequest> updateValidator) : IApiClientService
{
    public async Task<Result<IReadOnlyList<ApiClientDto>>> GetAllAsync(int? applicationId, int? environmentId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can view API clients."));
        }

        var clients = await apiClients.GetAllAsync(applicationId, environmentId, ct);
        return Result.Ok<IReadOnlyList<ApiClientDto>>(clients.Select(MapDto).ToList());
    }

    public async Task<Result<ApiClientCreatedDto>> CreateAsync(CreateApiClientRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can create API clients."));
        }

        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var clientId = request.ClientId.Trim();
        if (await apiClients.ClientIdExistsAsync(clientId, ct))
        {
            return Result.Fail(AppError.Conflict($"ClientId '{clientId}' already exists."));
        }

        var app = await applications.GetByIdAsync(request.ApplicationId, ct);
        if (app is null)
        {
            return Result.Fail(AppError.NotFound($"Application {request.ApplicationId} was not found."));
        }

        var env = await environments.GetByIdAsync(request.EnvironmentId, ct);
        if (env is null)
        {
            return Result.Fail(AppError.NotFound($"Environment {request.EnvironmentId} was not found."));
        }

        string? plainSecret = null;
        byte[]? secretHash = null;
        byte[]? secretSalt = null;
        if (request.GenerateSecret)
        {
            (plainSecret, secretHash, secretSalt) = secretHasher.GenerateSecret();
        }

        var client = new ApiClient
        {
            ClientId = clientId,
            Name = request.Name.Trim(),
            ApplicationId = app.ApplicationId,
            EnvironmentId = env.EnvironmentId,
            SecretHash = secretHash,
            SecretSalt = secretSalt,
            CertThumbprint = NormalizeThumbprint(request.CertThumbprint),
            AllowedIps = string.IsNullOrWhiteSpace(request.AllowedIps) ? null : request.AllowedIps.Trim(),
            ExpiresAt = request.ExpiresAt?.ToUniversalTime(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Application = app,
            Environment = env
        };

        apiClients.Add(client);
        await uow.SaveChangesAsync(ct);

        await audit.LogAsync(AuditActions.ApiClientCreated, true, app.ApplicationId, env.EnvironmentId, client.ClientId, ct: ct);
        return Result.Ok(new ApiClientCreatedDto(MapDto(client), plainSecret));
    }

    public async Task<Result<ApiClientDto>> UpdateAsync(int apiClientId, UpdateApiClientRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can update API clients."));
        }

        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var client = await apiClients.GetByIdAsync(apiClientId, ct);
        if (client is null)
        {
            return Result.Fail(AppError.NotFound($"API client {apiClientId} was not found."));
        }

        client.Name = request.Name.Trim();
        client.CertThumbprint = NormalizeThumbprint(request.CertThumbprint);
        client.AllowedIps = string.IsNullOrWhiteSpace(request.AllowedIps) ? null : request.AllowedIps.Trim();
        client.ExpiresAt = request.ExpiresAt?.ToUniversalTime();
        client.IsActive = request.IsActive;

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.ApiClientUpdated, true, client.ApplicationId, client.EnvironmentId,
            client.ClientId, $"Active={client.IsActive}", ct: ct);

        return Result.Ok(MapDto(client));
    }

    public async Task<Result<ApiClientCreatedDto>> RotateSecretAsync(int apiClientId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can rotate client secrets."));
        }

        var client = await apiClients.GetByIdAsync(apiClientId, ct);
        if (client is null)
        {
            return Result.Fail(AppError.NotFound($"API client {apiClientId} was not found."));
        }

        var (plainSecret, secretHash, secretSalt) = secretHasher.GenerateSecret();
        client.SecretHash = secretHash;
        client.SecretSalt = secretSalt;

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.ApiClientSecretRotated, true, client.ApplicationId, client.EnvironmentId, client.ClientId, ct: ct);

        return Result.Ok(new ApiClientCreatedDto(MapDto(client), plainSecret));
    }

    private static string? NormalizeThumbprint(string? thumbprint) =>
        string.IsNullOrWhiteSpace(thumbprint)
            ? null
            : thumbprint.Replace(" ", string.Empty, StringComparison.Ordinal)
                        .Replace(":", string.Empty, StringComparison.Ordinal)
                        .Trim()
                        .ToUpperInvariant();

    private static ApiClientDto MapDto(ApiClient c) =>
        new(
            c.ApiClientId,
            c.ClientId,
            c.Name,
            c.ApplicationId,
            c.Application.Code,
            c.EnvironmentId,
            c.Environment.Name,
            c.SecretHash is { Length: > 0 },
            c.CertThumbprint,
            c.AllowedIps,
            c.ExpiresAt,
            c.IsActive,
            c.CreatedAt,
            c.LastUsedAt);
}
