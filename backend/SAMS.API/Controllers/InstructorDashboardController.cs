using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/instructor/dashboard")]
[Authorize(Policy = "InstructorOnly")]
public sealed class InstructorDashboardController : ControllerBase
{
    private readonly IInstructorModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public InstructorDashboardController(
        IInstructorModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<InstructorDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InstructorDashboardDto>>> GetDashboard(CancellationToken cancellationToken)
    {
        var data = await _service.GetDashboardAsync(_currentUserService.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<InstructorDashboardDto>.Ok(data, "Instructor dashboard retrieved successfully."));
    }
}

