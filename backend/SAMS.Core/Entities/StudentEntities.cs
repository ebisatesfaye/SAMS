using SAMS.Core.Enums;

namespace SAMS.Core.Entities;

public sealed class Student
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public int SectionId { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public bool IsActive { get; set; } = true;

    public Section Section { get; set; } = null!;
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

public sealed class Enrollment
{
    public int EnrollmentId { get; set; }
    public int CourseOfferingId { get; set; }
    public int StudentId { get; set; }
    public DateTime EnrollmentDate { get; set; }
    public EnrollmentStatus EnrollmentStatus { get; set; } = EnrollmentStatus.Enrolled;

    public CourseOffering CourseOffering { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
}
