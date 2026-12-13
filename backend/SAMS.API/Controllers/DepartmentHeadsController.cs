using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/department-heads")]
[Authorize(Policy = "AdminOnly")]
public sealed class DepartmentHeadsController : ControllerBase
{
    private readonly IDepartmentHeadService _departmentHeadService;

    public DepartmentHeadsController(IDepartmentHeadService departmentHeadService)
    {
        _departmentHeadService = departmentHeadService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<DepartmentHeadAssignmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<DepartmentHeadAssignmentDto>>>> GetDepartmentHeads(
        CancellationToken cancellationToken)
    {
        var list = await _departmentHeadService.GetDepartmentHeadsAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<DepartmentHeadAssignmentDto>>.Ok(
            list,
            "Department head assignments retrieved successfully."));
    }

    [HttpPost("assign")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentHeadAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentHeadAssignmentDto>>> AssignDepartmentHead(
        [FromBody] AssignDepartmentHeadRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _departmentHeadService.AssignDepartmentHeadAsync(request, cancellationToken);
        return Ok(ApiResponse<DepartmentHeadAssignmentDto>.Ok(
            result,
            "Department head assigned successfully."));
    }

    [HttpDelete("{userId:int}")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentHeadAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentHeadAssignmentDto>>> UnassignDepartmentHead(
        int userId,
        CancellationToken cancellationToken)
    {
        var result = await _departmentHeadService.UnassignDepartmentHeadAsync(userId, cancellationToken);
        return Ok(ApiResponse<DepartmentHeadAssignmentDto>.Ok(
            result,
            "Department head unassigned successfully."));
    }
}

