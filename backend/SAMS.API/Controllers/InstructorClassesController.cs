using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/instructor/schedules")]
[Authorize(Policy = "InstructorOnly")]
public sealed class InstructorClassesController : ControllerBase
{
    private readonly IInstructorModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public InstructorClassesController(
        IInstructorModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<InstructorClassScheduleDto>>>> GetSchedules(
        [FromQuery] int? courseOfferingId = null,
        [FromQuery] byte? dayOfWeek = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var data = await _service.GetSchedulesAsync(
            _currentUserService.GetRequiredUserId(), courseOfferingId, dayOfWeek, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<InstructorClassScheduleDto>>.Ok(data, "Class schedules retrieved."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<InstructorClassScheduleDto>>> CreateSchedule(
        [FromBody] SaveClassScheduleRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateScheduleAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<InstructorClassScheduleDto>.Ok(created, "Class schedule created."));
    }

    [HttpPut("{scheduleId:int}")]
    public async Task<ActionResult<ApiResponse<InstructorClassScheduleDto>>> UpdateSchedule(
        int scheduleId,
        [FromBody] UpdateClassScheduleRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateScheduleAsync(
            _currentUserService.GetRequiredUserId(), scheduleId, request, cancellationToken);
        return Ok(ApiResponse<InstructorClassScheduleDto>.Ok(updated, "Class schedule updated."));
    }

    [HttpPatch("{scheduleId:int}/activate")]
    public async Task<ActionResult<ApiResponse<InstructorClassScheduleDto>>> ActivateSchedule(
        int scheduleId,
        CancellationToken cancellationToken)
    {
        var updated = await _service.SetScheduleActiveAsync(
            _currentUserService.GetRequiredUserId(), scheduleId, true, cancellationToken);
        return Ok(ApiResponse<InstructorClassScheduleDto>.Ok(updated, "Class schedule activated."));
    }

    [HttpPatch("{scheduleId:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<InstructorClassScheduleDto>>> DeactivateSchedule(
        int scheduleId,
        CancellationToken cancellationToken)
    {
        var updated = await _service.SetScheduleActiveAsync(
            _currentUserService.GetRequiredUserId(), scheduleId, false, cancellationToken);
        return Ok(ApiResponse<InstructorClassScheduleDto>.Ok(updated, "Class schedule deactivated."));
    }
}

