using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.API.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/department-head/dashboard")]
[Authorize(Policy = "DepartmentHeadOnly")]
public sealed class DepartmentHeadDashboardController : ControllerBase
{
    private readonly IDepartmentHeadModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public DepartmentHeadDashboardController(
        IDepartmentHeadModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<DepartmentHeadDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DepartmentHeadDashboardDto>>> GetDashboard(
        CancellationToken cancellationToken)
    {
        var data = await _service.GetDashboardAsync(_currentUserService.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<DepartmentHeadDashboardDto>.Ok(data, "Department Head dashboard retrieved successfully."));
    }
}

