namespace SAMS.Core.Entities;

public sealed class Instructor
{
    public int InstructorId { get; set; }
    public int UserId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public DateOnly? HireDate { get; set; }
    public bool IsActive { get; set; } = true;

    public User User { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public ICollection<CourseOfferingInstructor> CourseOfferingInstructors { get; set; } = new List<CourseOfferingInstructor>();
    public ICollection<AttendanceSession> AttendanceSessions { get; set; } = new List<AttendanceSession>();
}

public sealed class Course
{
    public int CourseId { get; set; }
    public int DepartmentId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int CreditHours { get; set; }
    public bool IsActive { get; set; } = true;

    public Department Department { get; set; } = null!;
    public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
}

public sealed class CourseOffering
{
    public int CourseOfferingId { get; set; }
    public int CourseId { get; set; }
    public int SemesterId { get; set; }
    public int SectionId { get; set; }
    public string OfferingCode { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public Course Course { get; set; } = null!;
    public Semester Semester { get; set; } = null!;
    public Section Section { get; set; } = null!;
    public ICollection<CourseOfferingInstructor> CourseOfferingInstructors { get; set; } = new List<CourseOfferingInstructor>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<ClassSchedule> ClassSchedules { get; set; } = new List<ClassSchedule>();
}

public sealed class CourseOfferingInstructor
{
    public int CourseOfferingId { get; set; }
    public int InstructorId { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime AssignedAt { get; set; }

    public CourseOffering CourseOffering { get; set; } = null!;
    public Instructor Instructor { get; set; } = null!;
}

public sealed class ClassSchedule
{
    public int ScheduleId { get; set; }
    public int CourseOfferingId { get; set; }
    public byte DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Room { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;

    public CourseOffering CourseOffering { get; set; } = null!;
    public ICollection<AttendanceSession> AttendanceSessions { get; set; } = new List<AttendanceSession>();
}
