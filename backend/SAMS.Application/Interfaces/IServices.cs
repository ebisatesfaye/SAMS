using SAMS.Application.DTOs;
using SAMS.Core.DTOs;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Application.Interfaces;

public interface IHealthService
{
    Task<HealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> GetCurrentProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateCurrentProfileAsync(
        int userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<IReadOnlyCollection<UserDto>> GetAllUsersAsync(
        int? departmentScopeId = null,
        string? search = null,
        int? roleId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<UserDto> GetUserByIdAsync(
        int userId,
        int? departmentScopeId = null,
        CancellationToken cancellationToken = default);
    Task<UserDto> CreateUserAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateUserAsync(int userId, UpdateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> ActivateUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserDto> DeactivateUserAsync(int userId, int actingUserId, CancellationToken cancellationToken = default);
}

public interface IRoleService
{
    Task<IReadOnlyCollection<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<RoleSummaryDto>> GetRoleSummariesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRoleDto>> GetUserRolesAsync(
        int userId,
        int? departmentScopeId = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRoleDto>> AssignRoleToUserAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRoleDto>> RemoveRoleFromUserAsync(
        int userId,
        int roleId,
        int actingUserId,
        CancellationToken cancellationToken = default);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(UserSummaryDto user);
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string storedHash);
}

public interface IUserRepository
{
    Task<User?> GetByIdWithRolesAsync(int userId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<User>> GetAllWithRolesAsync(
        int? departmentId = null,
        string? search = null,
        int? roleId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<int> CountActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IRoleRepository
{
    Task<IReadOnlyCollection<Role>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<RoleSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default);
    Task<Role?> GetByIdAsync(int roleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Role>> GetByIdsAsync(IEnumerable<int> roleIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRole>> GetUserRolesAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserRole?> GetUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken = default);
    Task AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken = default);
    void RemoveUserRole(UserRole userRole);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDatabaseHealthChecker
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
}

public interface ICollegeService
{
    Task<IReadOnlyCollection<CollegeDto>> GetCollegesAsync(
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<CollegeDto> GetCollegeByIdAsync(int collegeId, CancellationToken cancellationToken = default);
    Task<CollegeDto> CreateCollegeAsync(CreateCollegeRequestDto request, CancellationToken cancellationToken = default);
    Task<CollegeDto> UpdateCollegeAsync(int collegeId, UpdateCollegeRequestDto request, CancellationToken cancellationToken = default);
    Task<CollegeDto> SetCollegeActiveAsync(int collegeId, bool isActive, CancellationToken cancellationToken = default);
}

public interface IDepartmentService
{
    Task<IReadOnlyCollection<DepartmentDto>> GetDepartmentsAsync(
        int? collegeId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<DepartmentDto> GetDepartmentByIdAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequestDto request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> UpdateDepartmentAsync(int departmentId, UpdateDepartmentRequestDto request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> SetDepartmentActiveAsync(int departmentId, bool isActive, CancellationToken cancellationToken = default);
}

public interface IDepartmentHeadService
{
    Task<IReadOnlyCollection<DepartmentHeadAssignmentDto>> GetDepartmentHeadsAsync(CancellationToken cancellationToken = default);
    Task<DepartmentHeadAssignmentDto> AssignDepartmentHeadAsync(
        AssignDepartmentHeadRequestDto request,
        CancellationToken cancellationToken = default);
    Task<DepartmentHeadAssignmentDto> UnassignDepartmentHeadAsync(
        int userId,
        CancellationToken cancellationToken = default);
}

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public interface ICollegeRepository
{
    Task<IReadOnlyCollection<CollegeDto>> GetAllAsync(
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<College?> GetByIdAsync(int collegeId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<CollegeDto?> GetDtoByIdAsync(int collegeId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string collegeCode, int? excludeCollegeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(College college, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDepartmentRepository
{
    Task<IReadOnlyCollection<DepartmentDto>> GetAllAsync(
        int? collegeId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<Department?> GetByIdAsync(int departmentId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<DepartmentDto?> GetDtoByIdAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeInCollegeAsync(
        int collegeId,
        string departmentCode,
        int? excludeDepartmentId = null,
        CancellationToken cancellationToken = default);
    Task AddAsync(Department department, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAdminDashboardRepository
{
    Task<AdminDashboardDto> GetDashboardSnapshotAsync(DateTime checkedAtUtc, CancellationToken cancellationToken = default);
}

public interface IAcademicYearService
{
    Task<IReadOnlyCollection<AcademicYearDto>> GetAcademicYearsAsync(
        bool activeOnly = true,
        CancellationToken cancellationToken = default);
    Task<AcademicYearDto> CreateAcademicYearAsync(
        CreateAcademicYearRequestDto request,
        CancellationToken cancellationToken = default);
}

public interface IDepartmentHeadModuleService
{
    Task<int> ResolveAssignedDepartmentIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<DepartmentHeadDashboardDto> GetDashboardAsync(int actingUserId, CancellationToken cancellationToken = default);

    // Batches
    Task<IReadOnlyCollection<BatchDto>> GetBatchesAsync(
        int actingUserId,
        int? academicYearId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<BatchDto> CreateBatchAsync(int actingUserId, SaveBatchRequestDto request, CancellationToken cancellationToken = default);
    Task<BatchDto> UpdateBatchAsync(int actingUserId, int batchId, SaveBatchRequestDto request, CancellationToken cancellationToken = default);
    Task<BatchDto> SetBatchActiveAsync(int actingUserId, int batchId, bool isActive, CancellationToken cancellationToken = default);

    // Sections
    Task<IReadOnlyCollection<SectionDto>> GetSectionsAsync(
        int actingUserId,
        int? batchId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<SectionDto> CreateSectionAsync(int actingUserId, SaveSectionRequestDto request, CancellationToken cancellationToken = default);
    Task<SectionDto> UpdateSectionAsync(int actingUserId, int sectionId, SaveSectionRequestDto request, CancellationToken cancellationToken = default);
    Task<SectionDto> SetSectionActiveAsync(int actingUserId, int sectionId, bool isActive, CancellationToken cancellationToken = default);

    // Semesters
    Task<IReadOnlyCollection<SemesterDto>> GetSemestersAsync(
        int actingUserId,
        int? academicYearId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<SemesterDto> CreateSemesterAsync(int actingUserId, SaveSemesterRequestDto request, CancellationToken cancellationToken = default);
    Task<SemesterDto> UpdateSemesterAsync(int actingUserId, int semesterId, SaveSemesterRequestDto request, CancellationToken cancellationToken = default);
    Task<SemesterDto> SetSemesterActiveAsync(int actingUserId, int semesterId, bool isActive, CancellationToken cancellationToken = default);

    // Students
    Task<IReadOnlyCollection<StudentDto>> GetStudentsAsync(
        int actingUserId,
        int? batchId = null,
        int? sectionId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<StudentDto> CreateStudentAsync(int actingUserId, SaveStudentRequestDto request, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> BulkImportStudentsAsync(int actingUserId, BulkImportStudentsRequestDto request, CancellationToken cancellationToken = default);
    Task<StudentDto> UpdateStudentAsync(int actingUserId, int studentId, SaveStudentRequestDto request, CancellationToken cancellationToken = default);
    Task<StudentDto> SetStudentActiveAsync(int actingUserId, int studentId, bool isActive, CancellationToken cancellationToken = default);

    // Instructors
    Task<IReadOnlyCollection<InstructorDto>> GetInstructorsAsync(
        int actingUserId,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<InstructorDto> CreateInstructorAsync(int actingUserId, CreateInstructorRequestDto request, CancellationToken cancellationToken = default);
    Task<InstructorDto> UpdateInstructorAsync(int actingUserId, int instructorId, UpdateInstructorRequestDto request, CancellationToken cancellationToken = default);
    Task<InstructorDto> SetInstructorActiveAsync(int actingUserId, int instructorId, bool isActive, CancellationToken cancellationToken = default);

    // Courses
    Task<IReadOnlyCollection<CourseDto>> GetCoursesAsync(
        int actingUserId,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<CourseDto> CreateCourseAsync(int actingUserId, SaveCourseRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseDto> UpdateCourseAsync(int actingUserId, int courseId, SaveCourseRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseDto> SetCourseActiveAsync(int actingUserId, int courseId, bool isActive, CancellationToken cancellationToken = default);

    // Course Offerings, Instructor Assignment & Student Enrollment
    Task<IReadOnlyCollection<CourseOfferingDto>> GetCourseOfferingsAsync(
        int actingUserId,
        int? semesterId = null,
        int? sectionId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> CreateCourseOfferingAsync(int actingUserId, SaveCourseOfferingRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> UpdateCourseOfferingAsync(int actingUserId, int offeringId, SaveCourseOfferingRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> SetCourseOfferingActiveAsync(int actingUserId, int offeringId, bool isActive, CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> AssignOfferingInstructorAsync(int actingUserId, int offeringId, AssignOfferingInstructorRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> RemoveOfferingInstructorAsync(int actingUserId, int offeringId, int instructorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<EnrollmentDto>> GetOfferingEnrollmentsAsync(int actingUserId, int offeringId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<EnrollmentDto>> EnrollStudentAsync(int actingUserId, int offeringId, EnrollStudentRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<EnrollmentDto>> EnrollSectionStudentsAsync(int actingUserId, int offeringId, CancellationToken cancellationToken = default);
    Task<EnrollmentDto> UpdateEnrollmentStatusAsync(int actingUserId, int offeringId, int enrollmentId, UpdateEnrollmentStatusRequestDto request, CancellationToken cancellationToken = default);

    // Attendance Monitoring (Read-only for Department Head)
    Task<DepartmentAttendanceSummaryDto> GetAttendanceSummaryAsync(
        int actingUserId,
        int? semesterId = null,
        int? courseOfferingId = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(
        int actingUserId,
        int? courseOfferingId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);
    Task<DepartmentAttendanceSessionDetailDto> GetAttendanceSessionDetailAsync(
        int actingUserId,
        int sessionId,
        CancellationToken cancellationToken = default);
}

public interface IDepartmentHeadRepository
{
    Task<IReadOnlyCollection<AcademicYearDto>> GetAcademicYearsAsync(bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<bool> AcademicYearExistsByNameAsync(string yearName, CancellationToken cancellationToken = default);
    Task<AcademicYear?> GetAcademicYearByIdAsync(int academicYearId, CancellationToken cancellationToken = default);
    Task AddAcademicYearAsync(AcademicYear year, CancellationToken cancellationToken = default);
    Task ClearCurrentAcademicYearsAsync(CancellationToken cancellationToken = default);

    Task<DepartmentHeadDashboardDto> GetDashboardAsync(int departmentId, string headName, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<BatchDto>> GetBatchesAsync(int departmentId, int? academicYearId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<Batch?> GetBatchByIdAsync(int batchId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> BatchExistsAsync(int departmentId, int academicYearId, string batchName, int? excludeBatchId = null, CancellationToken cancellationToken = default);
    Task AddBatchAsync(Batch batch, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<SectionDto>> GetSectionsAsync(int departmentId, int? batchId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<Section?> GetSectionWithBatchAsync(int sectionId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> SectionExistsAsync(int batchId, string sectionName, int? excludeSectionId = null, CancellationToken cancellationToken = default);
    Task AddSectionAsync(Section section, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<SemesterDto>> GetSemestersAsync(int departmentId, int? academicYearId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<Semester?> GetSemesterByIdAsync(int semesterId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> SemesterExistsAsync(int academicYearId, int departmentId, string semesterName, int? excludeSemesterId = null, CancellationToken cancellationToken = default);
    Task AddSemesterAsync(Semester semester, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<StudentDto>> GetStudentsAsync(int departmentId, int? batchId, int? sectionId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<Student?> GetStudentWithSectionAsync(int studentId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> StudentNumberExistsAsync(string studentNumber, int? excludeStudentId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<string>> GetExistingStudentNumbersAsync(IEnumerable<string> studentNumbers, CancellationToken cancellationToken = default);
    Task AddStudentAsync(Student student, CancellationToken cancellationToken = default);
    Task AddStudentsRangeAsync(IEnumerable<Student> students, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<InstructorDto>> GetInstructorsAsync(int departmentId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<Instructor?> GetInstructorWithUserAsync(int instructorId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> EmployeeNumberExistsAsync(string employeeNumber, int? excludeInstructorId = null, CancellationToken cancellationToken = default);
    Task AddInstructorAsync(Instructor instructor, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CourseDto>> GetCoursesAsync(int departmentId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<Course?> GetCourseByIdAsync(int courseId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> CourseCodeExistsAsync(int departmentId, string courseCode, int? excludeCourseId = null, CancellationToken cancellationToken = default);
    Task AddCourseAsync(Course course, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CourseOfferingDto>> GetCourseOfferingsAsync(int departmentId, int? semesterId, int? sectionId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<CourseOffering?> GetCourseOfferingWithDetailsAsync(int offeringId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> OfferingCodeExistsAsync(int semesterId, string offeringCode, int? excludeOfferingId = null, CancellationToken cancellationToken = default);
    Task AddCourseOfferingAsync(CourseOffering offering, CancellationToken cancellationToken = default);

    Task<CourseOfferingInstructor?> GetOfferingInstructorAsync(int offeringId, int instructorId, CancellationToken cancellationToken = default);
    Task ClearPrimaryInstructorsAsync(int offeringId, CancellationToken cancellationToken = default);
    Task AddOfferingInstructorAsync(CourseOfferingInstructor assignment, CancellationToken cancellationToken = default);
    void RemoveOfferingInstructor(CourseOfferingInstructor assignment);

    Task<IReadOnlyCollection<EnrollmentDto>> GetOfferingEnrollmentsAsync(int offeringId, CancellationToken cancellationToken = default);
    Task<Enrollment?> GetEnrollmentByIdAsync(int enrollmentId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<bool> EnrollmentExistsAsync(int offeringId, int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<int>> GetActiveSectionStudentIdsAsync(int sectionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<int>> GetEnrolledStudentIdsAsync(int offeringId, CancellationToken cancellationToken = default);
    Task AddEnrollmentAsync(Enrollment enrollment, CancellationToken cancellationToken = default);
    Task AddEnrollmentsRangeAsync(IEnumerable<Enrollment> enrollments, CancellationToken cancellationToken = default);

    Task<DepartmentAttendanceSummaryDto> GetAttendanceSummaryAsync(int departmentId, int? semesterId, int? courseOfferingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(int departmentId, int? courseOfferingId, DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken = default);
    Task<DepartmentAttendanceSessionDetailDto?> GetAttendanceSessionDetailAsync(int departmentId, int sessionId, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IInstructorModuleService
{
    Task<InstructorDashboardDto> GetDashboardAsync(int actingUserId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<InstructorCourseOfferingDto>> GetAssignedCoursesAsync(
        int actingUserId,
        int? semesterId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<InstructorCourseDetailDto> GetAssignedCourseDetailAsync(
        int actingUserId,
        int courseOfferingId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<InstructorEnrolledStudentDto>> GetMyStudentsAsync(
        int actingUserId,
        int? courseOfferingId = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<InstructorStudentAttendanceHistoryDto> GetStudentAttendanceHistoryAsync(
        int actingUserId,
        int enrollmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<InstructorClassScheduleDto>> GetSchedulesAsync(
        int actingUserId,
        int? courseOfferingId = null,
        byte? dayOfWeek = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<InstructorClassScheduleDto> CreateScheduleAsync(
        int actingUserId,
        SaveClassScheduleRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InstructorClassScheduleDto> UpdateScheduleAsync(
        int actingUserId,
        int scheduleId,
        UpdateClassScheduleRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InstructorClassScheduleDto> SetScheduleActiveAsync(
        int actingUserId,
        int scheduleId,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<InstructorAttendanceSessionDetailDto> CreateAttendanceSessionAsync(
        int actingUserId,
        CreateAttendanceSessionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(
        int actingUserId,
        int? courseOfferingId = null,
        int? scheduleId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        SessionStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<InstructorAttendanceSessionDetailDto> GetAttendanceSessionDetailAsync(
        int actingUserId,
        int sessionId,
        CancellationToken cancellationToken = default);

    Task<InstructorAttendanceSessionDetailDto> SaveAttendanceRecordsAsync(
        int actingUserId,
        int sessionId,
        SaveAttendanceSessionRecordsRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InstructorAttendanceSessionDetailDto> CompleteAttendanceSessionAsync(
        int actingUserId,
        int sessionId,
        TimeOnly? endTime = null,
        CancellationToken cancellationToken = default);

    Task<InstructorAttendanceRecordDto> CorrectAttendanceRecordAsync(
        int actingUserId,
        int recordId,
        CorrectAttendanceRecordRequestDto request,
        CancellationToken cancellationToken = default);

    Task<InstructorAttendanceReportDto> GetAttendanceReportAsync(
        int actingUserId,
        int? courseOfferingId = null,
        int? semesterId = null,
        CancellationToken cancellationToken = default);
}

public interface IInstructorRepository
{
    Task<Instructor?> GetInstructorByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> IsInstructorAssignedToOfferingAsync(int instructorId, int courseOfferingId, CancellationToken cancellationToken = default);

    Task<InstructorDashboardDto> GetDashboardAsync(Instructor instructor, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<InstructorCourseOfferingDto>> GetAssignedCoursesAsync(int instructorId, int? semesterId, string? search, bool? isActive, CancellationToken cancellationToken = default);
    Task<InstructorCourseDetailDto?> GetAssignedCourseDetailAsync(int instructorId, int courseOfferingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<InstructorEnrolledStudentDto>> GetMyStudentsAsync(int instructorId, int? courseOfferingId, string? search, CancellationToken cancellationToken = default);
    Task<int?> GetEnrollmentOfferingIdAsync(int enrollmentId, CancellationToken cancellationToken = default);
    Task<InstructorStudentAttendanceHistoryDto?> GetStudentAttendanceHistoryAsync(int instructorId, int enrollmentId, CancellationToken cancellationToken = default);

    Task<CourseOffering?> GetCourseOfferingAsync(int courseOfferingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<InstructorClassScheduleDto>> GetSchedulesAsync(int instructorId, int? courseOfferingId, byte? dayOfWeek, bool? isActive, CancellationToken cancellationToken = default);
    Task<ClassSchedule?> GetScheduleWithOfferingAsync(int scheduleId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<string?> FindScheduleConflictAsync(int courseOfferingId, byte dayOfWeek, TimeOnly startTime, TimeOnly endTime, string? room, DateOnly effectiveFrom, DateOnly? effectiveTo, int? excludeScheduleId = null, CancellationToken cancellationToken = default);
    Task AddScheduleAsync(ClassSchedule schedule, CancellationToken cancellationToken = default);

    Task<bool> AttendanceSessionExistsAsync(int scheduleId, DateOnly sessionDate, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<int>> GetEnrolledEnrollmentIdsAsync(int courseOfferingId, CancellationToken cancellationToken = default);
    Task AddAttendanceSessionAsync(AttendanceSession session, CancellationToken cancellationToken = default);
    Task AddAttendanceRecordsRangeAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(int instructorId, int? courseOfferingId, int? scheduleId, DateOnly? fromDate, DateOnly? toDate, SessionStatus? status, CancellationToken cancellationToken = default);
    Task<AttendanceSession?> GetAttendanceSessionWithRecordsAsync(int sessionId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<InstructorAttendanceSessionDetailDto?> GetAttendanceSessionDetailAsync(int instructorId, int sessionId, CancellationToken cancellationToken = default);

    Task<AttendanceRecord?> GetAttendanceRecordWithSessionAndOfferingAsync(int recordId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task AddAttendanceChangeAsync(AttendanceChange change, CancellationToken cancellationToken = default);
    Task<InstructorAttendanceRecordDto?> GetAttendanceRecordDetailAsync(int recordId, CancellationToken cancellationToken = default);

    Task<InstructorAttendanceReportDto> GetAttendanceReportAsync(int instructorId, int? courseOfferingId, int? semesterId, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
