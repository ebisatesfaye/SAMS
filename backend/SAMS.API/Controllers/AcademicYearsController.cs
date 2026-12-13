using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/academic-years")]
public sealed class AcademicYearsController : ControllerBase
{
    private readonly IAcademicYearService _academicYearService;

    public AcademicYearsController(IAcademicYearService academicYearService)
    {
        _academicYearService = academicYearService;
    }

    [HttpGet]
    [Authorize(Policy = "DepartmentLeadership")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<AcademicYearDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AcademicYearDto>>>> GetAcademicYears(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var years = await _academicYearService.GetAcademicYearsAsync(activeOnly, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<AcademicYearDto>>.Ok(years, "Academic years retrieved successfully."));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(ApiResponse<AcademicYearDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AcademicYearDto>>> CreateAcademicYear(
        [FromBody] CreateAcademicYearRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _academicYearService.CreateAcademicYearAsync(request, cancellationToken);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<AcademicYearDto>.Ok(created, "Academic year created successfully."));
    }
}

