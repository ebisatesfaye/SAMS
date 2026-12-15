using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/instructor")]
[Authorize(Policy = "InstructorOnly")]
public sealed class InstructorCoursesController : ControllerBase
{
    private readonly IInstructorModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public InstructorCoursesController(
        IInstructorModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet("courses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<InstructorCourseOfferingDto>>>> GetMyCourses(
        [FromQuery] int? semesterId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var data = await _service.GetAssignedCoursesAsync(
            _currentUserService.GetRequiredUserId(), semesterId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<InstructorCourseOfferingDto>>.Ok(data, "Assigned courses retrieved."));
    }

    [HttpGet("courses/{courseOfferingId:int}")]
    public async Task<ActionResult<ApiResponse<InstructorCourseDetailDto>>> GetCourseDetail(
        int courseOfferingId,
        CancellationToken cancellationToken)
    {
        var data = await _service.GetAssignedCourseDetailAsync(
            _currentUserService.GetRequiredUserId(), courseOfferingId, cancellationToken);
        return Ok(ApiResponse<InstructorCourseDetailDto>.Ok(data, "Assigned course details retrieved."));
    }

    [HttpGet("students")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<InstructorEnrolledStudentDto>>>> GetMyStudents(
        [FromQuery] int? courseOfferingId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var data = await _service.GetMyStudentsAsync(
            _currentUserService.GetRequiredUserId(), courseOfferingId, search, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<InstructorEnrolledStudentDto>>.Ok(data, "Enrolled students retrieved."));
    }

    [HttpGet("students/{enrollmentId:int}/history")]
    public async Task<ActionResult<ApiResponse<InstructorStudentAttendanceHistoryDto>>> GetStudentHistory(
        int enrollmentId,
        CancellationToken cancellationToken)
    {
        var data = await _service.GetStudentAttendanceHistoryAsync(
            _currentUserService.GetRequiredUserId(), enrollmentId, cancellationToken);
        return Ok(ApiResponse<InstructorStudentAttendanceHistoryDto>.Ok(data, "Student attendance history retrieved."));
    }
}

