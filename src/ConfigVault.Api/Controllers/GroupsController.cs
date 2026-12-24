using ConfigVault.Api.Extensions;
using ConfigVault.Api.Models;
using ConfigVault.Application.Features.Groups;
using ConfigVault.Application.Features.Groups.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Controllers;

[ApiController]
[Route("api/v1/admin/groups")]
[Authorize(Policy = AuthorizationExtensions.AdminUserPolicy)]
[EnableRateLimiting(RateLimitingExtensions.ApiRateLimitPolicy)]
public sealed class GroupsController(IGroupService groupService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<GroupDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await groupService.GetAllAsync(ct);
        return result.ToActionResult(this);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<GroupDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var result = await groupService.GetByIdAsync(id, ct);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<GroupDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateGroupRequest request, CancellationToken ct)
    {
        var result = await groupService.CreateAsync(request, ct);
        return result.ToActionResult(this, "Group created.", StatusCodes.Status201Created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse<GroupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateGroupRequest request, CancellationToken ct)
    {
        var result = await groupService.UpdateAsync(id, request, ct);
        return result.ToActionResult(this, "Group updated.");
    }

    [HttpPost("{id:int}/members")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddMember(int id, [FromBody] AssignGroupMemberRequest request, CancellationToken ct)
    {
        var result = await groupService.AddMemberAsync(id, request, ct);
        return result.ToActionResult(this, "Member added to group.");
    }

    [HttpDelete("{id:int}/members/{userId:int}")]
    [Authorize(Policy = AuthorizationExtensions.SystemAdminPolicy)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveMember(int id, int userId, CancellationToken ct)
    {
        var result = await groupService.RemoveMemberAsync(id, userId, ct);
        return result.ToActionResult(this, "Member removed from group.");
    }

    [HttpPut("{id:int}/access")]
    [ProducesResponseType(typeof(ApiResponse<GroupAccessDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetAccess(int id, [FromBody] SetGroupAccessRequest request, CancellationToken ct)
    {
        var result = await groupService.SetAccessAsync(id, request, ct);
        return result.ToActionResult(this, "Group access updated.");
    }

    [HttpDelete("{id:int}/access/{applicationId:int}/{environmentId:int}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveAccess(int id, int applicationId, int environmentId, CancellationToken ct)
    {
        var result = await groupService.RemoveAccessAsync(id, applicationId, environmentId, ct);
        return result.ToActionResult(this, "Group access removed.");
    }
}
