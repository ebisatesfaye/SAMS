using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api")]
public sealed class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;
    private readonly ICurrentUserService _currentUserService;

    public RolesController(IRoleService roleService, ICurrentUserService currentUserService)
    {
        _roleService = roleService;
        _currentUserService = currentUserService;
    }

    [HttpGet("roles")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<RoleDto>>>> GetRoles(
        CancellationToken cancellationToken)
    {
        var roles = await _roleService.GetRolesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<RoleDto>>.Ok(roles, "Roles retrieved successfully."));
    }

    [HttpGet("roles/summary")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<RoleSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<RoleSummaryDto>>>> GetRoleSummaries(
        CancellationToken cancellationToken)
    {
        var summaries = await _roleService.GetRoleSummariesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<RoleSummaryDto>>.Ok(summaries, "Role summaries retrieved successfully."));
    }

    [HttpGet("users/{id:int}/roles")]
    [Authorize(Policy = "DepartmentLeadership")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<UserRoleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<UserRoleDto>>>> GetUserRoles(
        int id,
        CancellationToken cancellationToken)
    {
        var roles = await _roleService.GetUserRolesAsync(
            id,
            _currentUserService.ResolveDepartmentScopeId(),
            cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<UserRoleDto>>.Ok(roles, "User roles retrieved successfully."));
    }

    [HttpPost("users/{id:int}/roles")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<UserRoleDto>>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<UserRoleDto>>>> AssignRole(
        int id,
        [FromBody] AssignRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var roles = await _roleService.AssignRoleToUserAsync(id, request.RoleId, cancellationToken);
        return CreatedAtAction(
            nameof(GetUserRoles),
            new { id },
            ApiResponse<IReadOnlyCollection<UserRoleDto>>.Ok(roles, "Role assigned to user successfully."));
    }

    [HttpDelete("users/{id:int}/roles/{roleId:int}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<UserRoleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<UserRoleDto>>>> RemoveRole(
        int id,
        int roleId,
        CancellationToken cancellationToken)
    {
        var roles = await _roleService.RemoveRoleFromUserAsync(
            id,
            roleId,
            _currentUserService.GetRequiredUserId(),
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyCollection<UserRoleDto>>.Ok(roles, "Role removed from user successfully."));
    }
}
