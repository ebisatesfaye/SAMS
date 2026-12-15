using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/instructor/attendance")]
[Authorize(Policy = "InstructorOnly")]
public sealed class InstructorAttendanceController : ControllerBase
{
    private readonly IInstructorModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public InstructorAttendanceController(
        IInstructorModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpPost("sessions")]
    public async Task<ActionResult<ApiResponse<InstructorAttendanceSessionDetailDto>>> CreateSession(
        [FromBody] CreateAttendanceSessionRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateAttendanceSessionAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<InstructorAttendanceSessionDetailDto>.Ok(created, "Attendance session started with all enrolled students marked Present."));
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AttendanceSessionSummaryDto>>>> GetSessions(
        [FromQuery] int? courseOfferingId = null,
        [FromQuery] int? scheduleId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] SessionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var sessions = await _service.GetAttendanceSessionsAsync(
            _currentUserService.GetRequiredUserId(), courseOfferingId, scheduleId, fromDate, toDate, status, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<AttendanceSessionSummaryDto>>.Ok(sessions, "Attendance sessions retrieved."));
    }

    [HttpGet("sessions/{sessionId:int}")]
    public async Task<ActionResult<ApiResponse<InstructorAttendanceSessionDetailDto>>> GetSessionDetail(
        int sessionId,
        CancellationToken cancellationToken)
    {
        var detail = await _service.GetAttendanceSessionDetailAsync(
            _currentUserService.GetRequiredUserId(), sessionId, cancellationToken);
        return Ok(ApiResponse<InstructorAttendanceSessionDetailDto>.Ok(detail, "Attendance session details retrieved."));
    }

    [HttpPut("sessions/{sessionId:int}/records")]
    public async Task<ActionResult<ApiResponse<InstructorAttendanceSessionDetailDto>>> SaveRecords(
        int sessionId,
        [FromBody] SaveAttendanceSessionRecordsRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.SaveAttendanceRecordsAsync(
            _currentUserService.GetRequiredUserId(), sessionId, request, cancellationToken);
        return Ok(ApiResponse<InstructorAttendanceSessionDetailDto>.Ok(
            updated,
            request.CompleteSession ? "Attendance saved and session completed." : "Attendance saved successfully."));
    }

    [HttpPost("sessions/{sessionId:int}/complete")]
    public async Task<ActionResult<ApiResponse<InstructorAttendanceSessionDetailDto>>> CompleteSession(
        int sessionId,
        [FromQuery] TimeOnly? endTime = null,
        CancellationToken cancellationToken = default)
    {
        var completed = await _service.CompleteAttendanceSessionAsync(
            _currentUserService.GetRequiredUserId(), sessionId, endTime, cancellationToken);
        return Ok(ApiResponse<InstructorAttendanceSessionDetailDto>.Ok(completed, "Attendance session completed."));
    }

    [HttpPatch("records/{recordId:int}/correct")]
    public async Task<ActionResult<ApiResponse<InstructorAttendanceRecordDto>>> CorrectRecord(
        int recordId,
        [FromBody] CorrectAttendanceRecordRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.CorrectAttendanceRecordAsync(
            _currentUserService.GetRequiredUserId(), recordId, request, cancellationToken);
        return Ok(ApiResponse<InstructorAttendanceRecordDto>.Ok(updated, "Attendance record corrected and audit log recorded."));
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<InstructorAttendanceReportDto>>> GetSummary(
        [FromQuery] int? courseOfferingId = null,
        [FromQuery] int? semesterId = null,
        CancellationToken cancellationToken = default)
    {
        var report = await _service.GetAttendanceReportAsync(
            _currentUserService.GetRequiredUserId(), courseOfferingId, semesterId, cancellationToken);
        return Ok(ApiResponse<InstructorAttendanceReportDto>.Ok(report, "Instructor attendance report retrieved."));
    }
}

