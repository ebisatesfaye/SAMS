using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/department-head")]
[Authorize(Policy = "DepartmentHeadOnly")]
public sealed class DepartmentHeadAcademicController : ControllerBase
{
    private readonly IDepartmentHeadModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public DepartmentHeadAcademicController(
        IDepartmentHeadModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    // Batches
    [HttpGet("batches")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<BatchDto>>>> GetBatches(
        [FromQuery] int? academicYearId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetBatchesAsync(
            _currentUserService.GetRequiredUserId(), academicYearId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<BatchDto>>.Ok(result, "Batches retrieved successfully."));
    }

    [HttpPost("batches")]
    public async Task<ActionResult<ApiResponse<BatchDto>>> CreateBatch(
        [FromBody] SaveBatchRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateBatchAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<BatchDto>.Ok(created, "Batch created successfully."));
    }

    [HttpPut("batches/{id:int}")]
    public async Task<ActionResult<ApiResponse<BatchDto>>> UpdateBatch(
        int id,
        [FromBody] SaveBatchRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateBatchAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<BatchDto>.Ok(updated, "Batch updated successfully."));
    }

    [HttpPatch("batches/{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<BatchDto>>> ActivateBatch(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetBatchActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<BatchDto>.Ok(updated, "Batch activated successfully."));
    }

    [HttpPatch("batches/{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<BatchDto>>> DeactivateBatch(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetBatchActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<BatchDto>.Ok(updated, "Batch deactivated successfully."));
    }

    // Sections
    [HttpGet("sections")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<SectionDto>>>> GetSections(
        [FromQuery] int? batchId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetSectionsAsync(
            _currentUserService.GetRequiredUserId(), batchId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<SectionDto>>.Ok(result, "Sections retrieved successfully."));
    }

    [HttpPost("sections")]
    public async Task<ActionResult<ApiResponse<SectionDto>>> CreateSection(
        [FromBody] SaveSectionRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateSectionAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<SectionDto>.Ok(created, "Section created successfully."));
    }

    [HttpPut("sections/{id:int}")]
    public async Task<ActionResult<ApiResponse<SectionDto>>> UpdateSection(
        int id,
        [FromBody] SaveSectionRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateSectionAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<SectionDto>.Ok(updated, "Section updated successfully."));
    }

    [HttpPatch("sections/{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<SectionDto>>> ActivateSection(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetSectionActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<SectionDto>.Ok(updated, "Section activated successfully."));
    }

    [HttpPatch("sections/{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<SectionDto>>> DeactivateSection(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetSectionActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<SectionDto>.Ok(updated, "Section deactivated successfully."));
    }

    // Semesters
    [HttpGet("semesters")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<SemesterDto>>>> GetSemesters(
        [FromQuery] int? academicYearId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetSemestersAsync(
            _currentUserService.GetRequiredUserId(), academicYearId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<SemesterDto>>.Ok(result, "Semesters retrieved successfully."));
    }

    [HttpPost("semesters")]
    public async Task<ActionResult<ApiResponse<SemesterDto>>> CreateSemester(
        [FromBody] SaveSemesterRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateSemesterAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<SemesterDto>.Ok(created, "Semester created successfully."));
    }

    [HttpPut("semesters/{id:int}")]
    public async Task<ActionResult<ApiResponse<SemesterDto>>> UpdateSemester(
        int id,
        [FromBody] SaveSemesterRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateSemesterAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<SemesterDto>.Ok(updated, "Semester updated successfully."));
    }

    [HttpPatch("semesters/{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<SemesterDto>>> ActivateSemester(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetSemesterActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<SemesterDto>.Ok(updated, "Semester activated successfully."));
    }

    [HttpPatch("semesters/{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<SemesterDto>>> DeactivateSemester(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetSemesterActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<SemesterDto>.Ok(updated, "Semester deactivated successfully."));
    }
}

