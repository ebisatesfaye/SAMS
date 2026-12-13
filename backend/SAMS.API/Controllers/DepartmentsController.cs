using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public sealed class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _departmentService;

    public DepartmentsController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<DepartmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<DepartmentDto>>>> GetDepartments(
        [FromQuery] int? collegeId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var departments = await _departmentService.GetDepartmentsAsync(collegeId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<DepartmentDto>>.Ok(departments, "Departments retrieved successfully."));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> GetDepartmentById(
        int id,
        CancellationToken cancellationToken)
    {
        var department = await _departmentService.GetDepartmentByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<DepartmentDto>.Ok(department, "Department retrieved successfully."));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> CreateDepartment(
        [FromBody] CreateDepartmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _departmentService.CreateDepartmentAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetDepartmentById),
            new { id = created.DepartmentId },
            ApiResponse<DepartmentDto>.Ok(created, "Department created successfully."));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> UpdateDepartment(
        int id,
        [FromBody] UpdateDepartmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _departmentService.UpdateDepartmentAsync(id, request, cancellationToken);
        return Ok(ApiResponse<DepartmentDto>.Ok(updated, "Department updated successfully."));
    }

    [HttpPatch("{id:int}/activate")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> ActivateDepartment(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _departmentService.SetDepartmentActiveAsync(id, true, cancellationToken);
        return Ok(ApiResponse<DepartmentDto>.Ok(updated, "Department activated successfully."));
    }

    [HttpPatch("{id:int}/deactivate")]
    [ProducesResponseType(typeof(ApiResponse<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> DeactivateDepartment(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _departmentService.SetDepartmentActiveAsync(id, false, cancellationToken);
        return Ok(ApiResponse<DepartmentDto>.Ok(updated, "Department deactivated successfully."));
    }
}

