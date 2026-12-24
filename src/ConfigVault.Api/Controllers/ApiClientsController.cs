using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.ApiClients;
using ConfigVault.Application.Features.ApiClients.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin/clients")]
[Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class ApiClientsController(IApiClientService apiClientService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ApiClientDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] int? applicationId, [FromQuery] int? environmentId, CancellationToken ct)
    {
        var result = await apiClientService.GetAllAsync(applicationId, environmentId, ct);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ApiClientCreatedDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateApiClientRequest request, CancellationToken ct)
    {
        var result = await apiClientService.CreateAsync(request, ct);
        return result.ToActionResult(this, "API client created. Copy the secret now — it will not be shown again.", StatusCodes.Status201Created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ApiClientDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateApiClientRequest request, CancellationToken ct)
    {
        var result = await apiClientService.UpdateAsync(id, request, ct);
        return result.ToActionResult(this, "API client updated.");
    }

    [HttpPost("{id:int}/rotate-secret")]
    [ProducesResponseType(typeof(ApiResponse<ApiClientCreatedDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RotateSecret(int id, CancellationToken ct)
    {
        var result = await apiClientService.RotateSecretAsync(id, ct);
        return result.ToActionResult(this, "Client secret rotated. Copy the new secret now — it will not be shown again.");
    }
}
