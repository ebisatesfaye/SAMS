namespace SAMS.Core.Entities;

public sealed class College
{
    public int CollegeId { get; set; }
    public string CollegeCode { get; set; } = string.Empty;
    public string CollegeName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public ICollection<Department> Departments { get; set; } = new List<Department>();
}

public sealed class Department
{
    public int DepartmentId { get; set; }
    public int CollegeId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public College College { get; set; } = null!;
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Semester> Semesters { get; set; } = new List<Semester>();
    public ICollection<Batch> Batches { get; set; } = new List<Batch>();
    public ICollection<Instructor> Instructors { get; set; } = new List<Instructor>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public sealed class AcademicYear
{
    public int AcademicYearId { get; set; }
    public string YearName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public ICollection<Semester> Semesters { get; set; } = new List<Semester>();
    public ICollection<Batch> Batches { get; set; } = new List<Batch>();
}

public sealed class Semester
{
    public int SemesterId { get; set; }
    public int AcademicYearId { get; set; }
    public int DepartmentId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; } = true;

    public AcademicYear AcademicYear { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
}

public sealed class Batch
{
    public int BatchId { get; set; }
    public int DepartmentId { get; set; }
    public int AcademicYearId { get; set; }
    public string BatchName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public Department Department { get; set; } = null!;
    public AcademicYear AcademicYear { get; set; } = null!;
    public ICollection<Section> Sections { get; set; } = new List<Section>();
}

public sealed class Section
{
    public int SectionId { get; set; }
    public int BatchId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Batch Batch { get; set; } = null!;
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
}
