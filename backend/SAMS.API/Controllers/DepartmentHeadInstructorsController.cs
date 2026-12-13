using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/department-head/instructors")]
[Authorize(Policy = "DepartmentHeadOnly")]
public sealed class DepartmentHeadInstructorsController : ControllerBase
{
    private readonly IDepartmentHeadModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public DepartmentHeadInstructorsController(
        IDepartmentHeadModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<InstructorDto>>>> GetInstructors(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetInstructorsAsync(
            _currentUserService.GetRequiredUserId(), search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<InstructorDto>>.Ok(result, "Instructors retrieved successfully."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<InstructorDto>>> CreateInstructor(
        [FromBody] CreateInstructorRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateInstructorAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<InstructorDto>.Ok(created, "Instructor and linked user account created successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<InstructorDto>>> UpdateInstructor(
        int id,
        [FromBody] UpdateInstructorRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateInstructorAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<InstructorDto>.Ok(updated, "Instructor updated successfully."));
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<InstructorDto>>> ActivateInstructor(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetInstructorActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<InstructorDto>.Ok(updated, "Instructor activated successfully."));
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<InstructorDto>>> DeactivateInstructor(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetInstructorActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<InstructorDto>.Ok(updated, "Instructor deactivated successfully."));
    }
}

