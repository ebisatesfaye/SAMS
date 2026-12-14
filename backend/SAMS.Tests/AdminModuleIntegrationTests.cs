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
using SAMS.Infrastructure.Persistence;
using Xunit;

namespace SAMS.Tests;

public sealed class AdminModuleIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestJwtKey = "TEST_ONLY_INTEGRATION_SIGNING_KEY_AT_LEAST_32_CHARS";
    private readonly WebApplicationFactory<Program> _baseFactory;

    public AdminModuleIntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        _baseFactory = baseFactory;
    }

    private WebApplicationFactory<Program> CreateIsolatedFactory()
    {
        var dbName = $"SAMS_Admin_{Guid.NewGuid()}";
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

        var admin = new User
        {
            UserId = 10,
            FirstName = "Abebe",
            LastName = "Kebede",
            Email = "admin@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("AdminPass#123"),
            IsActive = true
        };
        var deptHead = new User
        {
            UserId = 11,
            FirstName = "Sara",
            LastName = "Ahmed",
            Email = "sara.head@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("HeadPass#123"),
            IsActive = true
        };
        var instructor = new User
        {
            UserId = 12,
            FirstName = "Mohammed",
            LastName = "Ali",
            Email = "ali.inst@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("InstPass#123"),
            IsActive = true
        };

        dbContext.Users.AddRange(admin, deptHead, instructor);
        dbContext.UserRoles.AddRange(
            new UserRole { UserId = 10, RoleId = 1 },
            new UserRole { UserId = 11, RoleId = 2 },
            new UserRole { UserId = 12, RoleId = 3 });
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
    public async Task Colleges_Departments_DeptHeadAssignment_AndDashboard_WorkEndToEnd()
    {
        using var factory = CreateIsolatedFactory();
        using var adminClient = factory.CreateClient();
        var token = await LoginAsync(adminClient, "admin@haramaya.edu.et", "AdminPass#123");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create College
        var createCollegeRes = await adminClient.PostAsJsonAsync("/api/colleges", new CreateCollegeRequestDto
        {
            CollegeCode = "cci",
            CollegeName = "College of Computing and Informatics"
        });
        Assert.Equal(HttpStatusCode.Created, createCollegeRes.StatusCode);
        var college = (await createCollegeRes.Content.ReadFromJsonAsync<ApiResponse<CollegeDto>>())!.Data!;
        Assert.Equal("CCI", college.CollegeCode);

        // Duplicate CollegeCode -> 409
        var dupCollegeRes = await adminClient.PostAsJsonAsync("/api/colleges", new CreateCollegeRequestDto
        {
            CollegeCode = "CCI",
            CollegeName = "Duplicate"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupCollegeRes.StatusCode);

        // Update College
        var updateCollegeRes = await adminClient.PutAsJsonAsync($"/api/colleges/{college.CollegeId}", new UpdateCollegeRequestDto
        {
            CollegeCode = "CCI",
            CollegeName = "Computing & Informatics"
        });
        Assert.Equal(HttpStatusCode.OK, updateCollegeRes.StatusCode);

        // 2. Create Department under College
        var createDeptRes = await adminClient.PostAsJsonAsync("/api/departments", new CreateDepartmentRequestDto
        {
            CollegeId = college.CollegeId,
            DepartmentCode = "swe",
            DepartmentName = "Software Engineering"
        });
        Assert.Equal(HttpStatusCode.Created, createDeptRes.StatusCode);
        var dept = (await createDeptRes.Content.ReadFromJsonAsync<ApiResponse<DepartmentDto>>())!.Data!;
        Assert.Equal("SWE", dept.DepartmentCode);

        // Duplicate DepartmentCode in same College -> 409
        var dupDeptRes = await adminClient.PostAsJsonAsync("/api/departments", new CreateDepartmentRequestDto
        {
            CollegeId = college.CollegeId,
            DepartmentCode = "SWE",
            DepartmentName = "Software Eng Dup"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupDeptRes.StatusCode);

        // 3. Assign non-Department-Head user (12) -> 400
        var invalidAssignRes = await adminClient.PostAsJsonAsync("/api/department-heads/assign", new AssignDepartmentHeadRequestDto
        {
            UserId = 12,
            DepartmentId = dept.DepartmentId
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidAssignRes.StatusCode);

        // Assign Department Head (11) to Department -> 200
        var assignRes = await adminClient.PostAsJsonAsync("/api/department-heads/assign", new AssignDepartmentHeadRequestDto
        {
            UserId = 11,
            DepartmentId = dept.DepartmentId
        });
        Assert.Equal(HttpStatusCode.OK, assignRes.StatusCode);
        var assigned = (await assignRes.Content.ReadFromJsonAsync<ApiResponse<DepartmentHeadAssignmentDto>>())!.Data!;
        Assert.Equal(dept.DepartmentId, assigned.DepartmentId);

        // 4. Dashboard reflects real counts & recent activities (no fake data)
        var dashRes = await adminClient.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);
        var dash = (await dashRes.Content.ReadFromJsonAsync<ApiResponse<AdminDashboardDto>>())!.Data!;
        Assert.Equal(1, dash.TotalColleges);
        Assert.Equal(1, dash.TotalDepartments);
        Assert.Equal(3, dash.TotalUsers);
        Assert.Equal(0, dash.TotalStudents);
        Assert.Equal(0, dash.TotalCourses);
        Assert.NotEmpty(dash.RecentActivities);
        Assert.Contains(dash.RecentActivities, a => a.Activity == "College registered" && a.ActorOrSubject == "CCI");
        Assert.Contains(dash.RecentActivities, a => a.Activity == "Department added");

        // 5. System settings endpoint never exposes secrets
        var settingsRes = await adminClient.GetAsync("/api/admin/settings");
        Assert.Equal(HttpStatusCode.OK, settingsRes.StatusCode);
        var settingsBody = await settingsRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain(TestJwtKey, settingsBody);
        Assert.DoesNotContain("Password", settingsBody, StringComparison.OrdinalIgnoreCase);

        // 6. Unassign Department Head -> triggers real warning notification for missing head
        var unassignRes = await adminClient.DeleteAsync("/api/department-heads/11");
        Assert.Equal(HttpStatusCode.OK, unassignRes.StatusCode);

        var dashAfterUnassign = (await (await adminClient.GetAsync("/api/admin/dashboard"))
            .Content.ReadFromJsonAsync<ApiResponse<AdminDashboardDto>>())!.Data!;
        Assert.Contains(dashAfterUnassign.Notifications, n => n.Id == "missing-dept-heads");

        // 7. Deactivate & Activate Department & College
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PatchAsync($"/api/departments/{dept.DepartmentId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PatchAsync($"/api/departments/{dept.DepartmentId}/activate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PatchAsync($"/api/colleges/{college.CollegeId}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PatchAsync($"/api/colleges/{college.CollegeId}/activate", null)).StatusCode);
    }

    [Fact]
    public async Task NonAdmins_AreForbiddenFromAdminEndpoints()
    {
        using var factory = CreateIsolatedFactory();
        using var headClient = factory.CreateClient();
        var token = await LoginAsync(headClient, "sara.head@haramaya.edu.et", "HeadPass#123");
        headClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/colleges")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/departments")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/department-heads")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/admin/settings")).StatusCode);
    }
}

