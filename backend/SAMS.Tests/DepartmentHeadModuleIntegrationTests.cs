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

public sealed class DepartmentHeadModuleIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestJwtKey = "TEST_ONLY_INTEGRATION_SIGNING_KEY_AT_LEAST_32_CHARS";
    private readonly WebApplicationFactory<Program> _baseFactory;

    public DepartmentHeadModuleIntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        _baseFactory = baseFactory;
    }

    private WebApplicationFactory<Program> CreateIsolatedFactory()
    {
        var dbName = $"SAMS_DeptHead_{Guid.NewGuid()}";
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
        dbContext.Departments.AddRange(
            new Department { DepartmentId = 1, CollegeId = 1, DepartmentCode = "SWE", DepartmentName = "Software Engineering", IsActive = true },
            new Department { DepartmentId = 2, CollegeId = 1, DepartmentCode = "CS", DepartmentName = "Computer Science", IsActive = true });

        dbContext.AcademicYears.Add(new AcademicYear
        {
            AcademicYearId = 1,
            YearName = "2025/2026",
            StartDate = new DateOnly(2025, 9, 1),
            EndDate = new DateOnly(2026, 7, 15),
            IsCurrent = true,
            IsActive = true
        });

        var head1 = new User
        {
            UserId = 11,
            FirstName = "Sara",
            LastName = "Ahmed",
            Email = "head.swe@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("HeadPass#123"),
            DepartmentId = 1,
            IsActive = true
        };
        var head2 = new User
        {
            UserId = 12,
            FirstName = "Tola",
            LastName = "Girma",
            Email = "head.cs@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("HeadPass#123"),
            DepartmentId = 2,
            IsActive = true
        };
        var admin = new User
        {
            UserId = 10,
            FirstName = "Abebe",
            LastName = "Kebede",
            Email = "admin@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("AdminPass#123"),
            IsActive = true
        };

        dbContext.Users.AddRange(admin, head1, head2);
        dbContext.UserRoles.AddRange(
            new UserRole { UserId = 10, RoleId = 1 },
            new UserRole { UserId = 11, RoleId = 2 },
            new UserRole { UserId = 12, RoleId = 2 });
        dbContext.SaveChanges();

        return factory;
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = password
        });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDto>>())!.Data!.AccessToken;
    }

    [Fact]
    public async Task DepartmentHead_FullAcademicStudentsCoursesOfferingsAndMonitoring_Works()
    {
        using var factory = CreateIsolatedFactory();
        using var client = factory.CreateClient();
        var token = await LoginAsync(client, "head.swe@haramaya.edu.et", "HeadPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Select existing Academic Year
        var yearsRes = await client.GetAsync("/api/academic-years");
        Assert.Equal(HttpStatusCode.OK, yearsRes.StatusCode);
        var years = (await yearsRes.Content.ReadFromJsonAsync<ApiResponse<List<AcademicYearDto>>>())!.Data!;
        Assert.Single(years);

        // 2. Batch CRUD
        var batchRes = await client.PostAsJsonAsync("/api/department-head/batches", new SaveBatchRequestDto
        {
            AcademicYearId = 1,
            BatchName = "2025 Intake"
        });
        Assert.Equal(HttpStatusCode.Created, batchRes.StatusCode);
        var batch = (await batchRes.Content.ReadFromJsonAsync<ApiResponse<BatchDto>>())!.Data!;

        // 3. Section CRUD
        var sectionRes = await client.PostAsJsonAsync("/api/department-head/sections", new SaveSectionRequestDto
        {
            BatchId = batch.BatchId,
            SectionName = "Section A"
        });
        Assert.Equal(HttpStatusCode.Created, sectionRes.StatusCode);
        var section = (await sectionRes.Content.ReadFromJsonAsync<ApiResponse<SectionDto>>())!.Data!;

        // 4. Semester CRUD + EndDate validation
        var badSemesterRes = await client.PostAsJsonAsync("/api/department-head/semesters", new SaveSemesterRequestDto
        {
            AcademicYearId = 1,
            SemesterName = "Invalid Sem",
            StartDate = new DateOnly(2026, 2, 1),
            EndDate = new DateOnly(2026, 1, 1)
        });
        Assert.Equal(HttpStatusCode.BadRequest, badSemesterRes.StatusCode);

        var semesterRes = await client.PostAsJsonAsync("/api/department-head/semesters", new SaveSemesterRequestDto
        {
            AcademicYearId = 1,
            SemesterName = "Semester I",
            StartDate = new DateOnly(2025, 9, 10),
            EndDate = new DateOnly(2026, 1, 25)
        });
        Assert.Equal(HttpStatusCode.Created, semesterRes.StatusCode);
        var semester = (await semesterRes.Content.ReadFromJsonAsync<ApiResponse<SemesterDto>>())!.Data!;

        // 5. Students CRUD + Bulk Import
        var studentRes = await client.PostAsJsonAsync("/api/department-head/students", new SaveStudentRequestDto
        {
            StudentNumber = "UGR/001/18",
            FirstName = "Hanna",
            LastName = "Tesfaye",
            SectionId = section.SectionId,
            EnrollmentDate = new DateOnly(2025, 9, 15)
        });
        Assert.Equal(HttpStatusCode.Created, studentRes.StatusCode);
        var student = (await studentRes.Content.ReadFromJsonAsync<ApiResponse<StudentDto>>())!.Data!;

        var bulkRes = await client.PostAsJsonAsync("/api/department-head/students/bulk-import", new BulkImportStudentsRequestDto
        {
            SectionId = section.SectionId,
            Students = new[]
            {
                new BulkStudentRowDto
                {
                    StudentNumber = "UGR/002/18",
                    FirstName = "Beka",
                    LastName = "Chala",
                    EnrollmentDate = new DateOnly(2025, 9, 15)
                }
            }
        });
        Assert.Equal(HttpStatusCode.Created, bulkRes.StatusCode);

        // 6. Instructor registration automatically creates User + Instructor role
        var instRes = await client.PostAsJsonAsync("/api/department-head/instructors", new CreateInstructorRequestDto
        {
            FirstName = "Mohammed",
            LastName = "Ali",
            Email = "ali.swe@haramaya.edu.et",
            EmployeeNumber = "EMP-SWE-01",
            HireDate = new DateOnly(2023, 1, 1),
            InitialPassword = "InstPass#123"
        });
        Assert.Equal(HttpStatusCode.Created, instRes.StatusCode);
        var instJson = await instRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", instJson, StringComparison.OrdinalIgnoreCase);
        var instructor = (await instRes.Content.ReadFromJsonAsync<ApiResponse<InstructorDto>>())!.Data!;

        // Auto-created instructor account can log in immediately
        using var instClient = factory.CreateClient();
        var instToken = await LoginAsync(instClient, "ali.swe@haramaya.edu.et", "InstPass#123");
        Assert.False(string.IsNullOrWhiteSpace(instToken));

        // 7. Course + CourseOffering + Assign Instructor + Enroll Section Students
        var courseRes = await client.PostAsJsonAsync("/api/department-head/courses", new SaveCourseRequestDto
        {
            CourseCode = "SEng2021",
            CourseTitle = "Data Structures",
            CreditHours = 4
        });
        Assert.Equal(HttpStatusCode.Created, courseRes.StatusCode);
        var course = (await courseRes.Content.ReadFromJsonAsync<ApiResponse<CourseDto>>())!.Data!;

        var offeringRes = await client.PostAsJsonAsync("/api/department-head/course-offerings", new SaveCourseOfferingRequestDto
        {
            CourseId = course.CourseId,
            SemesterId = semester.SemesterId,
            SectionId = section.SectionId,
            OfferingCode = "SENG2021-A"
        });
        Assert.Equal(HttpStatusCode.Created, offeringRes.StatusCode);
        var offering = (await offeringRes.Content.ReadFromJsonAsync<ApiResponse<CourseOfferingDto>>())!.Data!;

        var assignInstRes = await client.PostAsJsonAsync(
            $"/api/department-head/course-offerings/{offering.CourseOfferingId}/instructors",
            new AssignOfferingInstructorRequestDto { InstructorId = instructor.InstructorId, IsPrimary = true });
        Assert.Equal(HttpStatusCode.OK, assignInstRes.StatusCode);

        var enrollSecRes = await client.PostAsync(
            $"/api/department-head/course-offerings/{offering.CourseOfferingId}/enrollments/enroll-section",
            null);
        Assert.Equal(HttpStatusCode.OK, enrollSecRes.StatusCode);
        var enrollments = (await enrollSecRes.Content.ReadFromJsonAsync<ApiResponse<List<EnrollmentDto>>>())!.Data!;
        Assert.Equal(2, enrollments.Count);

        // 8. Seed an AttendanceSession & AttendanceRecords to verify monitoring + real Dashboard AttendanceRate
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SAMSDbContext>();
            var schedule = new ClassSchedule
            {
                CourseOfferingId = offering.CourseOfferingId,
                DayOfWeek = 1,
                StartTime = new TimeOnly(8, 30),
                EndTime = new TimeOnly(10, 30),
                Room = "Room 204",
                EffectiveFrom = new DateOnly(2025, 9, 15),
                IsActive = true
            };
            db.ClassSchedules.Add(schedule);
            await db.SaveChangesAsync();

            var session = new AttendanceSession
            {
                ScheduleId = schedule.ScheduleId,
                InstructorId = instructor.InstructorId,
                SessionDate = new DateOnly(2025, 10, 1),
                StartTime = new TimeOnly(8, 30),
                EndTime = new TimeOnly(10, 0),
                SessionStatus = SessionStatus.Completed
            };
            db.AttendanceSessions.Add(session);
            await db.SaveChangesAsync();

            db.AttendanceRecords.AddRange(
                new AttendanceRecord
                {
                    AttendanceSessionId = session.AttendanceSessionId,
                    EnrollmentId = enrollments[0].EnrollmentId,
                    AttendanceStatus = AttendanceStatus.Present
                },
                new AttendanceRecord
                {
                    AttendanceSessionId = session.AttendanceSessionId,
                    EnrollmentId = enrollments[1].EnrollmentId,
                    AttendanceStatus = AttendanceStatus.Absent
                });
            await db.SaveChangesAsync();
        }

        var summaryRes = await client.GetAsync("/api/department-head/attendance/summary");
        Assert.Equal(HttpStatusCode.OK, summaryRes.StatusCode);
        var summary = (await summaryRes.Content.ReadFromJsonAsync<ApiResponse<DepartmentAttendanceSummaryDto>>())!.Data!;
        Assert.Equal(1, summary.TotalSessions);
        Assert.Equal(50.0m, summary.OverallAttendanceRatePercent);

        var dashRes = await client.GetAsync("/api/department-head/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);
        var dash = (await dashRes.Content.ReadFromJsonAsync<ApiResponse<DepartmentHeadDashboardDto>>())!.Data!;
        Assert.Equal(2, dash.TotalStudents);
        Assert.Equal(1, dash.TotalCourses);
        Assert.Equal(1, dash.ActiveClasses);
        Assert.Equal(50.0m, dash.AttendanceRatePercent);
        Assert.Equal("Software Engineering", dash.Department.DepartmentName);
        Assert.NotEmpty(dash.RecentActivities);
    }

    [Fact]
    public async Task DepartmentIsolation_PreventsCrossDepartmentAccess_AndBlocksNonDeptHeads()
    {
        using var factory = CreateIsolatedFactory();

        // Dept 1 creates batch, section, course, student
        using var head1Client = factory.CreateClient();
        var head1Token = await LoginAsync(head1Client, "head.swe@haramaya.edu.et", "HeadPass#123");
        head1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", head1Token);

        var batch1 = (await (await head1Client.PostAsJsonAsync("/api/department-head/batches",
            new SaveBatchRequestDto { AcademicYearId = 1, BatchName = "SWE-2025" }))
            .Content.ReadFromJsonAsync<ApiResponse<BatchDto>>())!.Data!;

        var section1 = (await (await head1Client.PostAsJsonAsync("/api/department-head/sections",
            new SaveSectionRequestDto { BatchId = batch1.BatchId, SectionName = "Sec 1" }))
            .Content.ReadFromJsonAsync<ApiResponse<SectionDto>>())!.Data!;

        var course1 = (await (await head1Client.PostAsJsonAsync("/api/department-head/courses",
            new SaveCourseRequestDto { CourseCode = "SWE101", CourseTitle = "Intro SWE", CreditHours = 3 }))
            .Content.ReadFromJsonAsync<ApiResponse<CourseDto>>())!.Data!;

        // Dept 2 Head tries to access/mutate Dept 1 records -> 403 Forbidden
        using var head2Client = factory.CreateClient();
        var head2Token = await LoginAsync(head2Client, "head.cs@haramaya.edu.et", "HeadPass#123");
        head2Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", head2Token);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await head2Client.PostAsJsonAsync("/api/department-head/sections",
                new SaveSectionRequestDto { BatchId = batch1.BatchId, SectionName = "Hack" })).StatusCode);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await head2Client.PostAsJsonAsync("/api/department-head/students",
                new SaveStudentRequestDto
                {
                    StudentNumber = "UGR/999/18",
                    FirstName = "Cross",
                    LastName = "Dept",
                    SectionId = section1.SectionId,
                    EnrollmentDate = new DateOnly(2025, 9, 1)
                })).StatusCode);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await head2Client.PutAsJsonAsync($"/api/department-head/courses/{course1.CourseId}",
                new SaveCourseRequestDto { CourseCode = "CS101", CourseTitle = "Tamper", CreditHours = 3 })).StatusCode);

        // Dept 2 Head GET lists return empty (0 Dept 1 items)
        var head2Courses = (await (await head2Client.GetAsync("/api/department-head/courses"))
            .Content.ReadFromJsonAsync<ApiResponse<List<CourseDto>>>())!.Data!;
        Assert.Empty(head2Courses);

        // Admin cannot call DepartmentHeadOnly endpoints -> 403 Forbidden
        using var adminClient = factory.CreateClient();
        var adminToken = await LoginAsync(adminClient, "admin@haramaya.edu.et", "AdminPass#123");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await adminClient.GetAsync("/api/department-head/dashboard")).StatusCode);
    }
}

