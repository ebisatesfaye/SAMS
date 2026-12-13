using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public sealed class CollegesController : ControllerBase
{
    private readonly ICollegeService _collegeService;

    public CollegesController(ICollegeService collegeService)
    {
        _collegeService = collegeService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<CollegeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<CollegeDto>>>> GetColleges(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var colleges = await _collegeService.GetCollegesAsync(search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<CollegeDto>>.Ok(colleges, "Colleges retrieved successfully."));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CollegeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CollegeDto>>> GetCollegeById(
        int id,
        CancellationToken cancellationToken)
    {
        var college = await _collegeService.GetCollegeByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<CollegeDto>.Ok(college, "College retrieved successfully."));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CollegeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CollegeDto>>> CreateCollege(
        [FromBody] CreateCollegeRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _collegeService.CreateCollegeAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetCollegeById),
            new { id = created.CollegeId },
            ApiResponse<CollegeDto>.Ok(created, "College created successfully."));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CollegeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CollegeDto>>> UpdateCollege(
        int id,
        [FromBody] UpdateCollegeRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _collegeService.UpdateCollegeAsync(id, request, cancellationToken);
        return Ok(ApiResponse<CollegeDto>.Ok(updated, "College updated successfully."));
    }

    [HttpPatch("{id:int}/activate")]
    [ProducesResponseType(typeof(ApiResponse<CollegeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CollegeDto>>> ActivateCollege(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _collegeService.SetCollegeActiveAsync(id, true, cancellationToken);
        return Ok(ApiResponse<CollegeDto>.Ok(updated, "College activated successfully."));
    }

    [HttpPatch("{id:int}/deactivate")]
    [ProducesResponseType(typeof(ApiResponse<CollegeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CollegeDto>>> DeactivateCollege(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _collegeService.SetCollegeActiveAsync(id, false, cancellationToken);
        return Ok(ApiResponse<CollegeDto>.Ok(updated, "College deactivated successfully."));
    }
}

