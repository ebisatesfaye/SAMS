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
public sealed class DepartmentHeadCoursesController : ControllerBase
{
    private readonly IDepartmentHeadModuleService _service;
    private readonly ICurrentUserService _currentUserService;

    public DepartmentHeadCoursesController(
        IDepartmentHeadModuleService service,
        ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    // Courses
    [HttpGet("courses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<CourseDto>>>> GetCourses(
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetCoursesAsync(
            _currentUserService.GetRequiredUserId(), search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<CourseDto>>.Ok(result, "Courses retrieved successfully."));
    }

    [HttpPost("courses")]
    public async Task<ActionResult<ApiResponse<CourseDto>>> CreateCourse(
        [FromBody] SaveCourseRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateCourseAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CourseDto>.Ok(created, "Course created successfully."));
    }

    [HttpPut("courses/{id:int}")]
    public async Task<ActionResult<ApiResponse<CourseDto>>> UpdateCourse(
        int id,
        [FromBody] SaveCourseRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateCourseAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<CourseDto>.Ok(updated, "Course updated successfully."));
    }

    [HttpPatch("courses/{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<CourseDto>>> ActivateCourse(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetCourseActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<CourseDto>.Ok(updated, "Course activated successfully."));
    }

    [HttpPatch("courses/{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<CourseDto>>> DeactivateCourse(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetCourseActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<CourseDto>.Ok(updated, "Course deactivated successfully."));
    }

    // Course Offerings
    [HttpGet("course-offerings")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<CourseOfferingDto>>>> GetCourseOfferings(
        [FromQuery] int? semesterId = null,
        [FromQuery] int? sectionId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetCourseOfferingsAsync(
            _currentUserService.GetRequiredUserId(), semesterId, sectionId, search, isActive, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<CourseOfferingDto>>.Ok(result, "Course offerings retrieved successfully."));
    }

    [HttpPost("course-offerings")]
    public async Task<ActionResult<ApiResponse<CourseOfferingDto>>> CreateCourseOffering(
        [FromBody] SaveCourseOfferingRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _service.CreateCourseOfferingAsync(_currentUserService.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CourseOfferingDto>.Ok(created, "Course offering created successfully."));
    }

    [HttpPut("course-offerings/{id:int}")]
    public async Task<ActionResult<ApiResponse<CourseOfferingDto>>> UpdateCourseOffering(
        int id,
        [FromBody] SaveCourseOfferingRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateCourseOfferingAsync(_currentUserService.GetRequiredUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<CourseOfferingDto>.Ok(updated, "Course offering updated successfully."));
    }

    [HttpPatch("course-offerings/{id:int}/activate")]
    public async Task<ActionResult<ApiResponse<CourseOfferingDto>>> ActivateCourseOffering(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetCourseOfferingActiveAsync(_currentUserService.GetRequiredUserId(), id, true, cancellationToken);
        return Ok(ApiResponse<CourseOfferingDto>.Ok(updated, "Course offering activated successfully."));
    }

    [HttpPatch("course-offerings/{id:int}/deactivate")]
    public async Task<ActionResult<ApiResponse<CourseOfferingDto>>> DeactivateCourseOffering(int id, CancellationToken cancellationToken)
    {
        var updated = await _service.SetCourseOfferingActiveAsync(_currentUserService.GetRequiredUserId(), id, false, cancellationToken);
        return Ok(ApiResponse<CourseOfferingDto>.Ok(updated, "Course offering deactivated successfully."));
    }

    // Instructor Assignment to Course Offering
    [HttpPost("course-offerings/{offeringId:int}/instructors")]
    public async Task<ActionResult<ApiResponse<CourseOfferingDto>>> AssignInstructor(
        int offeringId,
        [FromBody] AssignOfferingInstructorRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.AssignOfferingInstructorAsync(
            _currentUserService.GetRequiredUserId(), offeringId, request, cancellationToken);
        return Ok(ApiResponse<CourseOfferingDto>.Ok(updated, "Instructor assigned to course offering successfully."));
    }

    [HttpDelete("course-offerings/{offeringId:int}/instructors/{instructorId:int}")]
    public async Task<ActionResult<ApiResponse<CourseOfferingDto>>> RemoveInstructor(
        int offeringId,
        int instructorId,
        CancellationToken cancellationToken)
    {
        var updated = await _service.RemoveOfferingInstructorAsync(
            _currentUserService.GetRequiredUserId(), offeringId, instructorId, cancellationToken);
        return Ok(ApiResponse<CourseOfferingDto>.Ok(updated, "Instructor removed from course offering."));
    }

    // Student Enrollments in Course Offering
    [HttpGet("course-offerings/{offeringId:int}/enrollments")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<EnrollmentDto>>>> GetEnrollments(
        int offeringId,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetOfferingEnrollmentsAsync(
            _currentUserService.GetRequiredUserId(), offeringId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<EnrollmentDto>>.Ok(result, "Enrollments retrieved successfully."));
    }

    [HttpPost("course-offerings/{offeringId:int}/enrollments")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<EnrollmentDto>>>> EnrollStudent(
        int offeringId,
        [FromBody] EnrollStudentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.EnrollStudentAsync(
            _currentUserService.GetRequiredUserId(), offeringId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<IReadOnlyCollection<EnrollmentDto>>.Ok(result, "Student enrolled successfully."));
    }

    [HttpPost("course-offerings/{offeringId:int}/enrollments/enroll-section")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<EnrollmentDto>>>> EnrollSectionStudents(
        int offeringId,
        CancellationToken cancellationToken)
    {
        var result = await _service.EnrollSectionStudentsAsync(
            _currentUserService.GetRequiredUserId(), offeringId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<EnrollmentDto>>.Ok(result, "Eligible section students enrolled successfully."));
    }

    [HttpPatch("course-offerings/{offeringId:int}/enrollments/{enrollmentId:int}/status")]
    public async Task<ActionResult<ApiResponse<EnrollmentDto>>> UpdateEnrollmentStatus(
        int offeringId,
        int enrollmentId,
        [FromBody] UpdateEnrollmentStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _service.UpdateEnrollmentStatusAsync(
            _currentUserService.GetRequiredUserId(), offeringId, enrollmentId, request, cancellationToken);
        return Ok(ApiResponse<EnrollmentDto>.Ok(updated, "Enrollment status updated successfully."));
    }
}

