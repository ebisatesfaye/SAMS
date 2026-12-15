using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Infrastructure.Persistence;
using Xunit;

namespace SAMS.Tests;

public sealed class InstructorModuleIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestJwtKey = "TEST_ONLY_INTEGRATION_SIGNING_KEY_AT_LEAST_32_CHARS";
    private readonly WebApplicationFactory<Program> _baseFactory;

    public InstructorModuleIntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        _baseFactory = baseFactory;
    }

    private WebApplicationFactory<Program> CreateIsolatedFactory()
    {
        var dbName = $"SAMS_Instructor_{Guid.NewGuid()}";
        var factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SeedData:Enabled", "false");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Server=localhost;Port=3306;Database=sams_test;User=test_user;Password=test_placeholder;");
            builder.UseSetting("JwtSettings:SecretKey", TestJwtKey);
            builder.UseSetting("JwtSettings:Issuer", "SAMS.API");
            builder.UseSetting("JwtSettings:Audience", "SAMS.Frontend");
            builder.UseSetting("SeedAdmin:Email", string.Empty);
            builder.UseSetting("SeedAdmin:Password", string.Empty);

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<SAMSDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<SAMSDbContext>>();
                services.AddDbContext<SAMSDbContext>(options => options.UseInMemoryDatabase(dbName));
            });
        });

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SAMSDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        dbContext.Database.EnsureCreated();

        dbContext.Colleges.Add(new College
        {
            CollegeId = 1,
            CollegeCode = "CCI",
            CollegeName = "College of Computing",
            IsActive = true
        });
        dbContext.Departments.Add(new Department
        {
            DepartmentId = 1,
            CollegeId = 1,
            DepartmentCode = "CS",
            DepartmentName = "Computer Science",
            IsActive = true
        });
        dbContext.AcademicYears.Add(new AcademicYear
        {
            AcademicYearId = 1,
            YearName = "2025/2026",
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2027, 12, 31),
            IsCurrent = true,
            IsActive = true
        });
        dbContext.Semesters.Add(new Semester
        {
            SemesterId = 1,
            AcademicYearId = 1,
            DepartmentId = 1,
            SemesterName = "Semester I",
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2027, 12, 31),
            IsActive = true
        });
        dbContext.Batches.Add(new Batch
        {
            BatchId = 1,
            DepartmentId = 1,
            AcademicYearId = 1,
            BatchName = "2025 Intake",
            IsActive = true
        });
        dbContext.Sections.Add(new Section
        {
            SectionId = 1,
            BatchId = 1,
            SectionName = "Section A",
            IsActive = true
        });

        var instUser1 = new User
        {
            UserId = 21,
            FirstName = "Tesfaye",
            LastName = "Bekele",
            Email = "tesfaye@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("InstPass#123"),
            DepartmentId = 1,
            IsActive = true
        };
        var instUser2 = new User
        {
            UserId = 22,
            FirstName = "Abebe",
            LastName = "Tadesse",
            Email = "abebe@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("InstPass#123"),
            DepartmentId = 1,
            IsActive = true
        };
        var headUser = new User
        {
            UserId = 23,
            FirstName = "Sara",
            LastName = "Ahmed",
            Email = "head.cs@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("HeadPass#123"),
            DepartmentId = 1,
            IsActive = true
        };
        dbContext.Users.AddRange(instUser1, instUser2, headUser);

        var instructorRoleId = dbContext.Roles.First(r => r.RoleName == SystemRole.Instructor).RoleId;
        var deptHeadRoleId = dbContext.Roles.First(r => r.RoleName == SystemRole.DepartmentHead).RoleId;

        dbContext.UserRoles.AddRange(
            new UserRole { UserId = 21, RoleId = instructorRoleId },
            new UserRole { UserId = 22, RoleId = instructorRoleId },
            new UserRole { UserId = 23, RoleId = deptHeadRoleId });

        dbContext.Instructors.AddRange(
            new Instructor { InstructorId = 1, UserId = 21, EmployeeNumber = "EMP-201", DepartmentId = 1, IsActive = true },
            new Instructor { InstructorId = 2, UserId = 22, EmployeeNumber = "EMP-202", DepartmentId = 1, IsActive = true });

        dbContext.Courses.AddRange(
            new Course { CourseId = 1, DepartmentId = 1, CourseCode = "CS101", CourseTitle = "Data Structures", CreditHours = 3, IsActive = true },
            new Course { CourseId = 2, DepartmentId = 1, CourseCode = "CS201", CourseTitle = "Database Systems", CreditHours = 4, IsActive = true });

        dbContext.CourseOfferings.AddRange(
            new CourseOffering { CourseOfferingId = 1, CourseId = 1, SemesterId = 1, SectionId = 1, OfferingCode = "CS101-A", IsActive = true },
            new CourseOffering { CourseOfferingId = 2, CourseId = 2, SemesterId = 1, SectionId = 1, OfferingCode = "CS201-A", IsActive = true });

        dbContext.CourseOfferingInstructors.AddRange(
            new CourseOfferingInstructor { CourseOfferingId = 1, InstructorId = 1, IsPrimary = true },
            new CourseOfferingInstructor { CourseOfferingId = 2, InstructorId = 2, IsPrimary = true });

        dbContext.Students.AddRange(
            new Student { StudentId = 1, StudentNumber = "UG/001/25", FirstName = "Mekdes", LastName = "Alemu", SectionId = 1, EnrollmentDate = new DateOnly(2025, 9, 10), IsActive = true },
            new Student { StudentId = 2, StudentNumber = "UG/002/25", FirstName = "Dawit", LastName = "Kebede", SectionId = 1, EnrollmentDate = new DateOnly(2025, 9, 10), IsActive = true });

        dbContext.Enrollments.AddRange(
            new Enrollment { EnrollmentId = 1, CourseOfferingId = 1, StudentId = 1, EnrollmentStatus = EnrollmentStatus.Enrolled },
            new Enrollment { EnrollmentId = 2, CourseOfferingId = 1, StudentId = 2, EnrollmentStatus = EnrollmentStatus.Enrolled },
            new Enrollment { EnrollmentId = 3, CourseOfferingId = 2, StudentId = 1, EnrollmentStatus = EnrollmentStatus.Enrolled });

        dbContext.SaveChanges();
        return factory;
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto { Email = email, Password = password });
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDto>>();
        return body!.Data!.AccessToken;
    }

    [Fact]
    public async Task Instructor_FullWorkflow_CoursesSchedulesAttendanceHistoryCorrectionAndReport_Works()
    {
        using var factory = CreateIsolatedFactory();
        using var client = factory.CreateClient();

        var token = await LoginAsync(client, "tesfaye@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Assigned Courses returns only CourseOffering 1 (CS101-A)
        var coursesResp = await client.GetFromJsonAsync<ApiResponse<IReadOnlyCollection<InstructorCourseOfferingDto>>>("/api/instructor/courses");
        Assert.NotNull(coursesResp?.Data);
        var course = Assert.Single(coursesResp!.Data!);
        Assert.Equal("CS101", course.CourseCode);
        Assert.Equal(2, course.EnrolledStudentCount);

        // 2. Course Detail shows enrolled students
        var detailResp = await client.GetFromJsonAsync<ApiResponse<InstructorCourseDetailDto>>($"/api/instructor/courses/{course.CourseOfferingId}");
        Assert.Equal(2, detailResp!.Data!.EnrolledStudents.Count);

        // 3. Create Schedule for assigned course
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var scheduleResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 1,
            DayOfWeek = 1,
            StartTime = new TimeOnly(10, 0),
            EndTime = new TimeOnly(12, 0),
            Room = "Room 204",
            EffectiveFrom = today.AddDays(-7),
            EffectiveTo = today.AddDays(30)
        });
        Assert.Equal(HttpStatusCode.Created, scheduleResp.StatusCode);
        var schedule = (await scheduleResp.Content.ReadFromJsonAsync<ApiResponse<InstructorClassScheduleDto>>())!.Data!;

        // 4. Create Attendance Session -> all enrolled students default to Present
        var sessionResp = await client.PostAsJsonAsync("/api/instructor/attendance/sessions", new CreateAttendanceSessionRequestDto
        {
            ScheduleId = schedule.ScheduleId,
            SessionDate = today
        });
        Assert.Equal(HttpStatusCode.Created, sessionResp.StatusCode);
        var session = (await sessionResp.Content.ReadFromJsonAsync<ApiResponse<InstructorAttendanceSessionDetailDto>>())!.Data!;
        Assert.Equal("Open", session.Session.SessionStatus);
        Assert.Equal(2, session.Records.Count);
        Assert.All(session.Records, r => Assert.Equal("Present", r.AttendanceStatus));

        // Duplicate session for same ScheduleId + SessionDate rejected with 409 Conflict
        var dupSessionResp = await client.PostAsJsonAsync("/api/instructor/attendance/sessions", new CreateAttendanceSessionRequestDto
        {
            ScheduleId = schedule.ScheduleId,
            SessionDate = today
        });
        Assert.Equal(HttpStatusCode.Conflict, dupSessionResp.StatusCode);

        // 5. Mark second student Absent and complete session
        var firstRec = session.Records.ElementAt(0);
        var secondRec = session.Records.ElementAt(1);
        var saveResp = await client.PutAsJsonAsync($"/api/instructor/attendance/sessions/{session.Session.AttendanceSessionId}/records",
            new SaveAttendanceSessionRecordsRequestDto
            {
                CompleteSession = true,
                Records = new[]
                {
                    new SaveAttendanceRecordItemDto { AttendanceRecordId = firstRec.AttendanceRecordId, AttendanceStatus = AttendanceStatus.Present },
                    new SaveAttendanceRecordItemDto { AttendanceRecordId = secondRec.AttendanceRecordId, AttendanceStatus = AttendanceStatus.Absent, Remarks = "Medical excuse pending" }
                }
            });
        saveResp.EnsureSuccessStatusCode();
        var saved = (await saveResp.Content.ReadFromJsonAsync<ApiResponse<InstructorAttendanceSessionDetailDto>>())!.Data!;
        Assert.Equal("Completed", saved.Session.SessionStatus);
        Assert.Equal(1, saved.Session.PresentCount);
        Assert.Equal(1, saved.Session.AbsentCount);

        // Completed session cannot be bulk-saved again directly
        var resaveResp = await client.PutAsJsonAsync($"/api/instructor/attendance/sessions/{session.Session.AttendanceSessionId}/records",
            new SaveAttendanceSessionRecordsRequestDto
            {
                CompleteSession = false,
                Records = new[]
                {
                    new SaveAttendanceRecordItemDto { AttendanceRecordId = secondRec.AttendanceRecordId, AttendanceStatus = AttendanceStatus.Late }
                }
            });
        Assert.Equal(HttpStatusCode.BadRequest, resaveResp.StatusCode);

        // 6. Correct attendance record with required reason -> updates record & records AttendanceChange audit log
        var badCorrection = await client.PatchAsJsonAsync($"/api/instructor/attendance/records/{secondRec.AttendanceRecordId}/correct",
            new CorrectAttendanceRecordRequestDto { NewStatus = AttendanceStatus.Late, ChangeReason = "" });
        Assert.Equal(HttpStatusCode.BadRequest, badCorrection.StatusCode);

        var correctResp = await client.PatchAsJsonAsync($"/api/instructor/attendance/records/{secondRec.AttendanceRecordId}/correct",
            new CorrectAttendanceRecordRequestDto
            {
                NewStatus = AttendanceStatus.Late,
                ChangeReason = "Student presented late bus delay note",
                Remarks = "Verified by instructor"
            });
        correctResp.EnsureSuccessStatusCode();
        var corrected = (await correctResp.Content.ReadFromJsonAsync<ApiResponse<InstructorAttendanceRecordDto>>())!.Data!;
        Assert.Equal("Late", corrected.AttendanceStatus);
        var audit = Assert.Single(corrected.Changes);
        Assert.Equal("Absent", audit.PreviousStatus);
        Assert.Equal("Late", audit.NewStatus);
        Assert.Equal("Student presented late bus delay note", audit.ChangeReason);

        // Verify no duplicate AttendanceRecords exist in DB for the enrollment in this session
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SAMSDbContext>();
            var count = db.AttendanceRecords.Count(r => r.AttendanceSessionId == session.Session.AttendanceSessionId);
            Assert.Equal(2, count);
        }

        // 7. Report & Dashboard reflect live data (1 Present + 1 Late => 100% present/late attendance rate)
        var reportAllResp = await client.GetFromJsonAsync<ApiResponse<InstructorAttendanceReportDto>>("/api/instructor/attendance/summary");
        Assert.NotNull(reportAllResp?.Data);
        Assert.Equal(2, reportAllResp!.Data!.StudentBreakdown.Count);

        var reportResp = await client.GetFromJsonAsync<ApiResponse<InstructorAttendanceReportDto>>("/api/instructor/attendance/summary?courseOfferingId=1");
        Assert.Equal(1, reportResp!.Data!.PresentCount);
        Assert.Equal(1, reportResp.Data.LateCount);
        Assert.Equal(0, reportResp.Data.AbsentCount);
        Assert.Equal(100.0m, reportResp.Data.OverallAttendanceRatePercent);

        // Student attendance history endpoint returns session-by-session records for assigned offering
        var historyResp = await client.GetFromJsonAsync<ApiResponse<InstructorStudentAttendanceHistoryDto>>("/api/instructor/students/2/history");
        Assert.NotNull(historyResp?.Data);
        Assert.Equal("UG/002/25", historyResp!.Data!.StudentNumber);
        var histItem = Assert.Single(historyResp.Data.Sessions);
        Assert.Equal("Late", histItem.AttendanceStatus);
        Assert.Equal(1, histItem.ChangesCount);

        var dashResp = await client.GetFromJsonAsync<ApiResponse<InstructorDashboardDto>>("/api/instructor/dashboard");
        Assert.Equal(1, dashResp!.Data!.MyCourses);
        Assert.Equal(2, dashResp.Data.TotalStudents);
        Assert.Equal(100.0m, dashResp.Data.AttendanceRatePercent);
        Assert.NotEmpty(dashResp.Data.RecentActivities);
    }

    [Fact]
    public async Task InstructorOwnership_PreventsAccessingOtherInstructorCourses_AndBlocksNonInstructors()
    {
        using var factory = CreateIsolatedFactory();
        using var client = factory.CreateClient();

        // Instructor 1 (assigned to Offering 1 only) tries to access Offering 2 (assigned to Instructor 2)
        var inst1Token = await LoginAsync(client, "tesfaye@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inst1Token);

        var otherCourseResp = await client.GetAsync("/api/instructor/courses/2");
        Assert.Equal(HttpStatusCode.Forbidden, otherCourseResp.StatusCode);

        var otherScheduleCreate = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 2,
            DayOfWeek = 2,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(11, 0),
            EffectiveFrom = new DateOnly(2026, 1, 1)
        });
        Assert.Equal(HttpStatusCode.Forbidden, otherScheduleCreate.StatusCode);

        var otherStudents = await client.GetAsync("/api/instructor/students?courseOfferingId=2");
        Assert.Equal(HttpStatusCode.Forbidden, otherStudents.StatusCode);

        var otherStudentHistory = await client.GetAsync("/api/instructor/students/3/history");
        Assert.Equal(HttpStatusCode.Forbidden, otherStudentHistory.StatusCode);

        // Department Head cannot hit /api/instructor/* routes (403 Forbidden)
        var headToken = await LoginAsync(client, "head.cs@haramaya.edu.et", "HeadPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", headToken);

        var nonInstDash = await client.GetAsync("/api/instructor/dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, nonInstDash.StatusCode);
    }

    [Fact]
    public async Task ScheduleConflictDetection_EnforcesInstructorRoomOfferingAndConsecutiveRules()
    {
        using var factory = CreateIsolatedFactory();

        // Add a second Section B and Offering 3 assigned to Instructor 1 so we can test cross-offering instructor conflicts
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SAMSDbContext>();
            db.Sections.Add(new Section { SectionId = 2, BatchId = 1, SectionName = "Section B", IsActive = true });
            db.CourseOfferings.Add(new CourseOffering
            {
                CourseOfferingId = 3,
                CourseId = 2,
                SemesterId = 1,
                SectionId = 2,
                OfferingCode = "CS201-B",
                IsActive = true
            });
            db.CourseOfferingInstructors.Add(new CourseOfferingInstructor
            {
                CourseOfferingId = 3,
                InstructorId = 1,
                IsPrimary = false
            });
            db.SaveChanges();
        }

        using var client = factory.CreateClient();
        var inst1Token = await LoginAsync(client, "tesfaye@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inst1Token);

        // Invalid time & date checks rejected with 400
        var invalidTimeResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 1,
            DayOfWeek = 1,
            StartTime = new TimeOnly(10, 30),
            EndTime = new TimeOnly(8, 30),
            EffectiveFrom = new DateOnly(2026, 2, 1)
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidTimeResp.StatusCode);

        var invalidDateResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 1,
            DayOfWeek = 1,
            StartTime = new TimeOnly(8, 30),
            EndTime = new TimeOnly(10, 30),
            EffectiveFrom = new DateOnly(2026, 5, 10),
            EffectiveTo = new DateOnly(2026, 5, 1)
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidDateResp.StatusCode);

        // 1. Schedule Offering 1 (CS101-A): Monday 08:30-10:30 in Room 204
        var s1Resp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 1,
            DayOfWeek = 1,
            StartTime = new TimeOnly(8, 30),
            EndTime = new TimeOnly(10, 30),
            Room = "Room 204",
            EffectiveFrom = new DateOnly(2026, 2, 1),
            EffectiveTo = new DateOnly(2026, 6, 30)
        });
        Assert.Equal(HttpStatusCode.Created, s1Resp.StatusCode);
        var s1 = (await s1Resp.Content.ReadFromJsonAsync<ApiResponse<InstructorClassScheduleDto>>())!.Data!;
        Assert.Equal("2025 Intake", s1.BatchName);

        // 2. Consecutive schedule on Offering 3 (CS201-B): Monday 10:30-12:00 (exact boundary) -> ALLOWED
        var consecutiveResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 3,
            DayOfWeek = 1,
            StartTime = new TimeOnly(10, 30),
            EndTime = new TimeOnly(12, 0),
            Room = "Room 205",
            EffectiveFrom = new DateOnly(2026, 2, 1),
            EffectiveTo = new DateOnly(2026, 6, 30)
        });
        Assert.Equal(HttpStatusCode.Created, consecutiveResp.StatusCode);

        // 3a. Same-instructor cross-offering overlap (Offering 3 Monday 09:00-10:15 overlaps Offering 1 08:30-10:30) -> 409 Conflict
        var instOverlapResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 3,
            DayOfWeek = 1,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(10, 15),
            Room = "Room 301",
            EffectiveFrom = new DateOnly(2026, 2, 1),
            EffectiveTo = new DateOnly(2026, 6, 30)
        });
        Assert.Equal(HttpStatusCode.Conflict, instOverlapResp.StatusCode);
        var instOverlapBody = await instOverlapResp.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Contains("Instructor schedule conflict", instOverlapBody!.Message, StringComparison.OrdinalIgnoreCase);

        // 3b. Same course offering overlap (Offering 3 Monday 11:00-12:30 overlaps Offering 3 10:30-12:00) -> 409 Conflict
        var sameOfferingOverlapResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 3,
            DayOfWeek = 1,
            StartTime = new TimeOnly(11, 0),
            EndTime = new TimeOnly(12, 30),
            Room = "Room 302",
            EffectiveFrom = new DateOnly(2026, 2, 1),
            EffectiveTo = new DateOnly(2026, 6, 30)
        });
        Assert.Equal(HttpStatusCode.Conflict, sameOfferingOverlapResp.StatusCode);
        var sameOfferingBody = await sameOfferingOverlapResp.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Contains("Schedule conflict", sameOfferingBody!.Message, StringComparison.OrdinalIgnoreCase);

        // 4. Same-day non-overlapping afternoon slot -> ALLOWED
        var afternoonResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 3,
            DayOfWeek = 1,
            StartTime = new TimeOnly(13, 30),
            EndTime = new TimeOnly(15, 0),
            Room = "Room 204",
            EffectiveFrom = new DateOnly(2026, 2, 1),
            EffectiveTo = new DateOnly(2026, 6, 30)
        });
        Assert.Equal(HttpStatusCode.Created, afternoonResp.StatusCode);

        // 5. Room conflict across DIFFERENT instructors (Instructor 2 on Offering 2 in Room 204 Monday 09:00-10:00) -> 409 Conflict
        var inst2Token = await LoginAsync(client, "abebe@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inst2Token);

        var roomConflictResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 2,
            DayOfWeek = 1,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(10, 0),
            Room = "  room 204 ",
            EffectiveFrom = new DateOnly(2026, 3, 1)
        });
        Assert.Equal(HttpStatusCode.Conflict, roomConflictResp.StatusCode);
        var roomConflictBody = await roomConflictResp.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Contains("Room conflict", roomConflictBody!.Message, StringComparison.OrdinalIgnoreCase);

        // 6. Deactivate s1 -> Instructor 2 CAN now book Room 204 Monday 09:00-10:00; then Instructor 1 reactivating s1 is rejected (409)
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inst1Token);
        var deactResp = await client.PatchAsync($"/api/instructor/schedules/{s1.ScheduleId}/deactivate", null);
        deactResp.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inst2Token);
        var roomNowFreeResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 2,
            DayOfWeek = 1,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(10, 0),
            Room = "Room 204",
            EffectiveFrom = new DateOnly(2026, 3, 1)
        });
        Assert.Equal(HttpStatusCode.Created, roomNowFreeResp.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inst1Token);
        var reactivateResp = await client.PatchAsync($"/api/instructor/schedules/{s1.ScheduleId}/activate", null);
        Assert.Equal(HttpStatusCode.Conflict, reactivateResp.StatusCode);
    }

    [Fact]
    public async Task QuickAttendanceLookup_FiltersByScheduleIdAndDate_AndIncludesScheduleId()
    {
        using var factory = CreateIsolatedFactory();
        using var client = factory.CreateClient();

        var token = await LoginAsync(client, "tesfaye@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var schResp = await client.PostAsJsonAsync("/api/instructor/schedules", new SaveClassScheduleRequestDto
        {
            CourseOfferingId = 1,
            DayOfWeek = 2,
            StartTime = new TimeOnly(8, 30),
            EndTime = new TimeOnly(10, 30),
            EffectiveFrom = today
        });
        Assert.Equal(HttpStatusCode.Created, schResp.StatusCode);
        var schedule = (await schResp.Content.ReadFromJsonAsync<ApiResponse<InstructorClassScheduleDto>>())!.Data!;

        var sessionResp = await client.PostAsJsonAsync("/api/instructor/attendance/sessions", new CreateAttendanceSessionRequestDto
        {
            ScheduleId = schedule.ScheduleId,
            SessionDate = today
        });
        Assert.Equal(HttpStatusCode.Created, sessionResp.StatusCode);

        var lookupResp = await client.GetFromJsonAsync<ApiResponse<IReadOnlyCollection<AttendanceSessionSummaryDto>>>(
            $"/api/instructor/attendance/sessions?scheduleId={schedule.ScheduleId}&fromDate={today:yyyy-MM-dd}&toDate={today:yyyy-MM-dd}");
        var found = Assert.Single(lookupResp!.Data!);
        Assert.Equal(schedule.ScheduleId, found.ScheduleId);
        Assert.Equal(today, found.SessionDate);
    }
}

