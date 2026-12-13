using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/department-head/attendance")]
[Authorize(Policy = "DepartmentHeadOnly")]
public sealed class DepartmentHeadAttendanceController : ControllerBase
{
    private readonly IDepartmentHeadModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public DepartmentHeadAttendanceController(
        IDepartmentHeadModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<DepartmentAttendanceSummaryDto>>> GetSummary(
        [FromQuery] int? semesterId = null,
        [FromQuery] int? courseOfferingId = null,
        CancellationToken cancellationToken = default)
    {
        var summary = await _service.GetAttendanceSummaryAsync(
            _currentUserService.GetRequiredUserId(), semesterId, courseOfferingId, cancellationToken);
        return Ok(ApiResponse<DepartmentAttendanceSummaryDto>.Ok(summary, "Department attendance summary retrieved."));
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AttendanceSessionSummaryDto>>>> GetSessions(
        [FromQuery] int? courseOfferingId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var sessions = await _service.GetAttendanceSessionsAsync(
            _currentUserService.GetRequiredUserId(), courseOfferingId, fromDate, toDate, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<AttendanceSessionSummaryDto>>.Ok(sessions, "Attendance sessions retrieved."));
    }

    [HttpGet("sessions/{sessionId:int}")]
    public async Task<ActionResult<ApiResponse<DepartmentAttendanceSessionDetailDto>>> GetSessionDetail(
        int sessionId,
        CancellationToken cancellationToken)
    {
        var detail = await _service.GetAttendanceSessionDetailAsync(
            _currentUserService.GetRequiredUserId(), sessionId, cancellationToken);
        return Ok(ApiResponse<DepartmentAttendanceSessionDetailDto>.Ok(detail, "Attendance session details retrieved."));
    }
}

