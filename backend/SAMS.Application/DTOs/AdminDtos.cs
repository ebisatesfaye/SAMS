namespace SAMS.Application.DTOs;

public sealed class CollegeDto
{
    public int CollegeId { get; init; }
    public string CollegeCode { get; init; } = string.Empty;
    public string CollegeName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public int DepartmentCount { get; init; }
}

public sealed class CreateCollegeRequestDto
{
    public string CollegeCode { get; init; } = string.Empty;
    public string CollegeName { get; init; } = string.Empty;
}

public sealed class UpdateCollegeRequestDto
{
    public string CollegeCode { get; init; } = string.Empty;
    public string CollegeName { get; init; } = string.Empty;
}

public sealed class DepartmentDto
{
    public int DepartmentId { get; init; }
    public int CollegeId { get; init; }
    public string CollegeCode { get; init; } = string.Empty;
    public string CollegeName { get; init; } = string.Empty;
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public int UserCount { get; init; }
    public string? AssignedHeadName { get; init; }
    public int? AssignedHeadUserId { get; init; }
}

public sealed class CreateDepartmentRequestDto
{
    public int CollegeId { get; init; }
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
}

public sealed class UpdateDepartmentRequestDto
{
    public int CollegeId { get; init; }
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
}

public sealed class AssignDepartmentHeadRequestDto
{
    public int UserId { get; init; }
    public int DepartmentId { get; init; }
}

public sealed class DepartmentHeadAssignmentDto
{
    public int UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public int? DepartmentId { get; init; }
    public string? DepartmentCode { get; init; }
    public string? DepartmentName { get; init; }
    public string? CollegeName { get; init; }
}

public sealed class RecentActivityDto
{
    public DateTime TimestampUtc { get; init; }
    public string Activity { get; init; } = string.Empty;
    public string ActorOrSubject { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
}

public sealed class SystemNotificationDto
{
    public string Id { get; init; } = string.Empty;
    public string Severity { get; init; } = "info";
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string TargetRoute { get; init; } = "/dashboard";
}

public sealed class InstitutionInfoDto
{
    public string InstitutionName { get; init; } = "Haramaya University";
    public string SystemName { get; init; } = "SAMS";
    public string Version { get; init; } = "v1.0.0";
    public string DatabaseStatus { get; init; } = "Connected";
    public DateTime CheckedAtUtc { get; init; }
}

public sealed class AdminDashboardDto
{
    public int TotalStudents { get; init; }
    public int TotalColleges { get; init; }
    public int ActiveColleges { get; init; }
    public int TotalDepartments { get; init; }
    public int ActiveDepartments { get; init; }
    public int TotalUsers { get; init; }
    public int ActiveUsers { get; init; }
    public int TotalCourses { get; init; }
    public IReadOnlyCollection<RecentActivityDto> RecentActivities { get; init; } = Array.Empty<RecentActivityDto>();
    public IReadOnlyCollection<SystemNotificationDto> Notifications { get; init; } = Array.Empty<SystemNotificationDto>();
    public InstitutionInfoDto Institution { get; init; } = new();
}

public sealed class SystemSettingsDto
{
    public string Environment { get; init; } = string.Empty;
    public string JwtIssuer { get; init; } = string.Empty;
    public string JwtAudience { get; init; } = string.Empty;
    public int JwtExpirationMinutes { get; init; }
    public string MySqlVersion { get; init; } = string.Empty;
    public IReadOnlyCollection<string> AllowedCorsOrigins { get; init; } = Array.Empty<string>();
}

