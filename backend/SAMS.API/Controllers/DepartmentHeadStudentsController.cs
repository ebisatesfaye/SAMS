using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/department-head/students")]
[Authorize(Policy = "DepartmentHeadOnly")]
public sealed class DepartmentHeadStudentsController : ControllerBase
{
    private readonly IDepartmentHeadModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public DepartmentHeadStudentsController(
        IDepartmentHeadModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<StudentDto>>>> GetStudents(
        [FromQuery] int? batchId = null,
        [FromQuery] int? sectionId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var students = await _service.GetStudentsAsync(
            _currentUserService.GetRequiredUserId(), batchId, sectionId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<StudentDto>>.Ok(students, "Students retrieved successfully."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<StudentDto>>> CreateStudent(
        [FromBody] SaveStudentRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateStudentAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<StudentDto>.Ok(created, "Student registered successfully."));
    }

    [HttpPost("bulk-import")]
    public async Task<ActionResult<ApiResponse<BulkImportResultDto>>> BulkImportStudents(
        [FromBody] BulkImportStudentsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.BulkImportStudentsAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<BulkImportResultDto>.Ok(result, $"{result.ImportedCount} student(s) imported successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<StudentDto>>> UpdateStudent(
        int id,
        [FromBody] SaveStudentRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateStudentAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<StudentDto>.Ok(updated, "Student updated successfully."));
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<StudentDto>>> ActivateStudent(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetStudentActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<StudentDto>.Ok(updated, "Student activated successfully."));
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<StudentDto>>> DeactivateStudent(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetStudentActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<StudentDto>.Ok(updated, "Student deactivated successfully."));
    }
}

