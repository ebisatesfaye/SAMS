using System.Text.Json.Serialization;
using SAMS.Core.Enums;

namespace SAMS.Application.DTOs;

public sealed class InstructorCourseOfferingDto
{
    public int CourseOfferingId { get; init; }
    public int CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int CreditHours { get; init; }
    public int SemesterId { get; init; }
    public string SemesterName { get; init; } = string.Empty;
    public int SectionId { get; init; }
    public string SectionName { get; init; } = string.Empty;
    public string BatchName { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public string OfferingCode { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public bool IsActive { get; init; }
    public int EnrolledStudentCount { get; init; }
    public int ScheduleCount { get; init; }
    public int TotalSessions { get; init; }
    public int CompletedSessions { get; init; }
    public decimal AttendanceRatePercent { get; init; }
}

public sealed class InstructorClassScheduleDto
{
    public int ScheduleId { get; init; }
    public int CourseOfferingId { get; init; }
    public string OfferingCode { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string BatchName { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public byte DayOfWeek { get; init; }
    public string DayName { get; init; } = string.Empty;
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public string? Room { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public bool IsActive { get; init; }
    public int SessionCount { get; init; }
}

public sealed class SaveClassScheduleRequestDto
{
    public int CourseOfferingId { get; init; }
    public byte DayOfWeek { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public string? Room { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
}

public sealed class UpdateClassScheduleRequestDto
{
    public byte DayOfWeek { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public string? Room { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
}

public sealed class InstructorEnrolledStudentDto
{
    public int EnrollmentId { get; init; }
    public int CourseOfferingId { get; init; }
    public string OfferingCode { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public int StudentId { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string StudentFullName { get; init; } = string.Empty;
    public string EnrollmentStatus { get; init; } = string.Empty;
    public DateTime EnrollmentDate { get; init; }
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public int TotalMarkedSessions { get; init; }
    public decimal AttendanceRatePercent { get; init; }
}

public sealed class InstructorCourseDetailDto
{
    public InstructorCourseOfferingDto Course { get; init; } = new();
    public IReadOnlyCollection<OfferingInstructorDto> Instructors { get; init; } = Array.Empty<OfferingInstructorDto>();
    public IReadOnlyCollection<InstructorClassScheduleDto> Schedules { get; init; } = Array.Empty<InstructorClassScheduleDto>();
    public IReadOnlyCollection<InstructorEnrolledStudentDto> EnrolledStudents { get; init; } = Array.Empty<InstructorEnrolledStudentDto>();
}

public sealed class CreateAttendanceSessionRequestDto
{
    public int ScheduleId { get; init; }
    public DateOnly SessionDate { get; init; }
    public TimeOnly? StartTime { get; init; }
}

public sealed class SaveAttendanceRecordItemDto
{
    public int AttendanceRecordId { get; init; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AttendanceStatus AttendanceStatus { get; init; }
    public string? Remarks { get; init; }
}

public sealed class SaveAttendanceSessionRecordsRequestDto
{
    public bool CompleteSession { get; init; }
    public TimeOnly? EndTime { get; init; }
    public IReadOnlyCollection<SaveAttendanceRecordItemDto> Records { get; init; } = Array.Empty<SaveAttendanceRecordItemDto>();
}

public sealed class CorrectAttendanceRecordRequestDto
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AttendanceStatus NewStatus { get; init; }
    public string ChangeReason { get; init; } = string.Empty;
    public string? Remarks { get; init; }
}

public sealed class InstructorAttendanceRecordDto
{
    public int AttendanceRecordId { get; init; }
    public int EnrollmentId { get; init; }
    public int StudentId { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public string AttendanceStatus { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public DateTime MarkedAt { get; init; }
    public IReadOnlyCollection<AttendanceChangeAuditDto> Changes { get; init; } = Array.Empty<AttendanceChangeAuditDto>();
}

public sealed class InstructorAttendanceSessionDetailDto
{
    public AttendanceSessionSummaryDto Session { get; init; } = new();
    public int ScheduleId { get; init; }
    public string? Room { get; init; }
    public IReadOnlyCollection<InstructorAttendanceRecordDto> Records { get; init; } = Array.Empty<InstructorAttendanceRecordDto>();
}

public sealed class InstructorAttendanceReportDto
{
    public int TotalCourses { get; init; }
    public int TotalSessions { get; init; }
    public int CompletedSessions { get; init; }
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public decimal OverallAttendanceRatePercent { get; init; }
    public IReadOnlyCollection<OfferingAttendanceSummaryDto> Offerings { get; init; } = Array.Empty<OfferingAttendanceSummaryDto>();
    public IReadOnlyCollection<InstructorEnrolledStudentDto> StudentBreakdown { get; init; } = Array.Empty<InstructorEnrolledStudentDto>();
}

public sealed class UpcomingClassDto
{
    public int ScheduleId { get; init; }
    public int CourseOfferingId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public string OfferingCode { get; init; } = string.Empty;
    public DateOnly NextDate { get; init; }
    public string DayName { get; init; } = string.Empty;
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public string? Room { get; init; }
    public bool HasSessionOnNextDate { get; init; }
    public int? ExistingSessionId { get; init; }
    public string? ExistingSessionStatus { get; init; }
}

public sealed class InstructorStudentAttendanceHistoryItemDto
{
    public int AttendanceSessionId { get; init; }
    public int AttendanceRecordId { get; init; }
    public DateOnly SessionDate { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly? EndTime { get; init; }
    public string? Room { get; init; }
    public string SessionStatus { get; init; } = string.Empty;
    public string AttendanceStatus { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public DateTime MarkedAt { get; init; }
    public int ChangesCount { get; init; }
}

public sealed class InstructorStudentAttendanceHistoryDto
{
    public int EnrollmentId { get; init; }
    public int CourseOfferingId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string OfferingCode { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public int StudentId { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string StudentFullName { get; init; } = string.Empty;
    public string EnrollmentStatus { get; init; } = string.Empty;
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public decimal AttendanceRatePercent { get; init; }
    public IReadOnlyCollection<InstructorStudentAttendanceHistoryItemDto> Sessions { get; init; } = Array.Empty<InstructorStudentAttendanceHistoryItemDto>();
}

public sealed class InstructorProfileSummaryDto
{
    public int InstructorId { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
}

public sealed class InstructorDashboardDto
{
    public int MyCourses { get; init; }
    public int TotalStudents { get; init; }
    public int UpcomingClassesCount { get; init; }
    public int OpenSessionsCount { get; init; }
    public decimal AttendanceRatePercent { get; init; }
    public InstructorProfileSummaryDto Profile { get; init; } = new();
    public IReadOnlyCollection<RecentActivityDto> RecentActivities { get; init; } = Array.Empty<RecentActivityDto>();
    public IReadOnlyCollection<UpcomingClassDto> UpcomingClasses { get; init; } = Array.Empty<UpcomingClassDto>();
    public IReadOnlyCollection<SystemNotificationDto> Notifications { get; init; } = Array.Empty<SystemNotificationDto>();
}
