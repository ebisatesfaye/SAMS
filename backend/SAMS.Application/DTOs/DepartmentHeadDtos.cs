using SAMS.Core.Enums;

namespace SAMS.Application.DTOs;

public sealed class AcademicYearDto
{
    public int AcademicYearId { get; init; }
    public string YearName { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public bool IsCurrent { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateAcademicYearRequestDto
{
    public string YearName { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public bool IsCurrent { get; init; }
}

public sealed class BatchDto
{
    public int BatchId { get; init; }
    public int DepartmentId { get; init; }
    public int AcademicYearId { get; init; }
    public string AcademicYearName { get; init; } = string.Empty;
    public string BatchName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public int SectionCount { get; init; }
}

public sealed class SaveBatchRequestDto
{
    public int AcademicYearId { get; init; }
    public string BatchName { get; init; } = string.Empty;
}

public sealed class SectionDto
{
    public int SectionId { get; init; }
    public int BatchId { get; init; }
    public string BatchName { get; init; } = string.Empty;
    public string AcademicYearName { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public int StudentCount { get; init; }
}

public sealed class SaveSectionRequestDto
{
    public int BatchId { get; init; }
    public string SectionName { get; init; } = string.Empty;
}

public sealed class SemesterDto
{
    public int SemesterId { get; init; }
    public int AcademicYearId { get; init; }
    public string AcademicYearName { get; init; } = string.Empty;
    public int DepartmentId { get; init; }
    public string SemesterName { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public bool IsActive { get; init; }
}

public sealed class SaveSemesterRequestDto
{
    public int AcademicYearId { get; init; }
    public string SemesterName { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
}

public sealed class StudentDto
{
    public int StudentId { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; init; } = string.Empty;
    public int SectionId { get; init; }
    public string SectionName { get; init; } = string.Empty;
    public int BatchId { get; init; }
    public string BatchName { get; init; } = string.Empty;
    public DateOnly EnrollmentDate { get; init; }
    public bool IsActive { get; init; }
}

public sealed class SaveStudentRequestDto
{
    public string StudentNumber { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public int SectionId { get; init; }
    public DateOnly EnrollmentDate { get; init; }
}

public sealed class BulkImportStudentsRequestDto
{
    public int SectionId { get; init; }
    public IReadOnlyCollection<BulkStudentRowDto> Students { get; init; } = Array.Empty<BulkStudentRowDto>();
}

public sealed class BulkStudentRowDto
{
    public string StudentNumber { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public DateOnly EnrollmentDate { get; init; }
}

public sealed class BulkImportResultDto
{
    public int ImportedCount { get; init; }
    public IReadOnlyCollection<StudentDto> ImportedStudents { get; init; } = Array.Empty<StudentDto>();
}

public sealed class InstructorDto
{
    public int InstructorId { get; init; }
    public int UserId { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public int DepartmentId { get; init; }
    public DateOnly? HireDate { get; init; }
    public bool IsActive { get; init; }
    public int AssignedOfferingCount { get; init; }
}

public sealed class CreateInstructorRequestDto
{
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public DateOnly? HireDate { get; init; }
    public string? InitialPassword { get; init; }
}

public sealed class UpdateInstructorRequestDto
{
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public DateOnly? HireDate { get; init; }
}

public sealed class CourseDto
{
    public int CourseId { get; init; }
    public int DepartmentId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int CreditHours { get; init; }
    public bool IsActive { get; init; }
    public int OfferingCount { get; init; }
}

public sealed class SaveCourseRequestDto
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int CreditHours { get; init; }
}

public sealed class OfferingInstructorDto
{
    public int InstructorId { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public DateTime AssignedAt { get; init; }
}

public sealed class CourseOfferingDto
{
    public int CourseOfferingId { get; init; }
    public int CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int SemesterId { get; init; }
    public string SemesterName { get; init; } = string.Empty;
    public int SectionId { get; init; }
    public string SectionName { get; init; } = string.Empty;
    public string BatchName { get; init; } = string.Empty;
    public string OfferingCode { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public int EnrollmentCount { get; init; }
    public IReadOnlyCollection<OfferingInstructorDto> Instructors { get; init; } = Array.Empty<OfferingInstructorDto>();
}

public sealed class SaveCourseOfferingRequestDto
{
    public int CourseId { get; init; }
    public int SemesterId { get; init; }
    public int SectionId { get; init; }
    public string OfferingCode { get; init; } = string.Empty;
}

public sealed class AssignOfferingInstructorRequestDto
{
    public int InstructorId { get; init; }
    public bool IsPrimary { get; init; }
}

public sealed class EnrollmentDto
{
    public int EnrollmentId { get; init; }
    public int CourseOfferingId { get; init; }
    public int StudentId { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string StudentFullName { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public DateTime EnrollmentDate { get; init; }
    public string EnrollmentStatus { get; init; } = string.Empty;
}

public sealed class EnrollStudentRequestDto
{
    public int StudentId { get; init; }
}

public sealed class UpdateEnrollmentStatusRequestDto
{
    public EnrollmentStatus EnrollmentStatus { get; init; }
}

public sealed class OfferingAttendanceSummaryDto
{
    public int CourseOfferingId { get; init; }
    public string OfferingCode { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string SemesterName { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public int TotalSessions { get; init; }
    public int CompletedSessions { get; init; }
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public decimal AttendanceRatePercent { get; init; }
}

public sealed class DepartmentAttendanceSummaryDto
{
    public int TotalSessions { get; init; }
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public decimal OverallAttendanceRatePercent { get; init; }
    public IReadOnlyCollection<OfferingAttendanceSummaryDto> Offerings { get; init; } = Array.Empty<OfferingAttendanceSummaryDto>();
}

public sealed class AttendanceSessionSummaryDto
{
    public int AttendanceSessionId { get; init; }
    public int ScheduleId { get; init; }
    public int CourseOfferingId { get; init; }
    public string OfferingCode { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public string InstructorName { get; init; } = string.Empty;
    public DateOnly SessionDate { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly? EndTime { get; init; }
    public string SessionStatus { get; init; } = string.Empty;
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
}

public sealed class AttendanceRecordDetailDto
{
    public int AttendanceRecordId { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public string AttendanceStatus { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public DateTime MarkedAt { get; init; }
    public IReadOnlyCollection<AttendanceChangeAuditDto> Changes { get; init; } = Array.Empty<AttendanceChangeAuditDto>();
}

public sealed class AttendanceChangeAuditDto
{
    public int AttendanceChangeId { get; init; }
    public string ChangedByName { get; init; } = string.Empty;
    public string PreviousStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
    public string ChangeReason { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
}

public sealed class DepartmentAttendanceSessionDetailDto
{
    public AttendanceSessionSummaryDto Session { get; init; } = new();
    public IReadOnlyCollection<AttendanceRecordDetailDto> Records { get; init; } = Array.Empty<AttendanceRecordDetailDto>();
}

public sealed class DepartmentInfoDto
{
    public int DepartmentId { get; init; }
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public string CollegeName { get; init; } = string.Empty;
    public string DepartmentHeadName { get; init; } = string.Empty;
    public int TotalStudents { get; init; }
    public int TotalCourses { get; init; }
    public int ActiveSections { get; init; }
}

public sealed class DepartmentHeadDashboardDto
{
    public int TotalStudents { get; init; }
    public int ActiveStudents { get; init; }
    public int TotalCourses { get; init; }
    public int ActiveClasses { get; init; }
    public int TotalInstructors { get; init; }
    public decimal AttendanceRatePercent { get; init; }
    public IReadOnlyCollection<RecentActivityDto> RecentActivities { get; init; } = Array.Empty<RecentActivityDto>();
    public IReadOnlyCollection<SystemNotificationDto> Notifications { get; init; } = Array.Empty<SystemNotificationDto>();
    public DepartmentInfoDto Department { get; init; } = new();
}

