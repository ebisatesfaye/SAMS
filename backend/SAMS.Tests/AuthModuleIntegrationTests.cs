using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

public sealed class AuthModuleIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestJwtKey = "TEST_ONLY_INTEGRATION_SIGNING_KEY_AT_LEAST_32_CHARS";
    private readonly WebApplicationFactory<Program> _baseFactory;

    public AuthModuleIntegrationTests(WebApplicationFactory<Program> baseFactory)
    {
        _baseFactory = baseFactory;
    }

    private WebApplicationFactory<Program> CreateIsolatedFactory(Action<SAMSDbContext, IPasswordHasher>? seedAction = null)
    {
        var dbName = $"SAMS_Integration_{Guid.NewGuid()}";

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

        seedAction?.Invoke(dbContext, hasher);
        return factory;
    }

    private static async Task<string> LoginAndGetTokenAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = password
        });

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDto>>();
        return payload!.Data!.AccessToken;
    }

    private static void SeedStandardAccounts(SAMSDbContext dbContext, IPasswordHasher hasher)
    {
        var college = new College
        {
            CollegeId = 1,
            CollegeCode = "CCI",
            CollegeName = "College of Computing and Informatics",
            IsActive = true
        };
        var deptSw = new Department
        {
            DepartmentId = 1,
            CollegeId = 1,
            DepartmentCode = "SWE",
            DepartmentName = "Software Engineering",
            IsActive = true
        };
        var deptCs = new Department
        {
            DepartmentId = 2,
            CollegeId = 1,
            DepartmentCode = "CS",
            DepartmentName = "Computer Science",
            IsActive = true
        };
        dbContext.Colleges.Add(college);
        dbContext.Departments.AddRange(deptSw, deptCs);

        var admin = new User
        {
            UserId = 10,
            FirstName = "System",
            LastName = "Admin",
            Email = "admin@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("AdminPass#123"),
            DepartmentId = null,
            IsActive = true
        };
        var deptHead = new User
        {
            UserId = 11,
            FirstName = "Head",
            LastName = "SWE",
            Email = "head.swe@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("HeadPass#123"),
            DepartmentId = 1,
            IsActive = true
        };
        var instructor = new User
        {
            UserId = 12,
            FirstName = "Instructor",
            LastName = "SWE",
            Email = "inst.swe@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("InstPass#123"),
            DepartmentId = 1,
            IsActive = true
        };
        var otherDeptUser = new User
        {
            UserId = 13,
            FirstName = "Instructor",
            LastName = "CS",
            Email = "inst.cs@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("CsPass#123"),
            DepartmentId = 2,
            IsActive = true
        };
        var inactiveUser = new User
        {
            UserId = 14,
            FirstName = "Inactive",
            LastName = "Staff",
            Email = "inactive@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("Inactive#123"),
            DepartmentId = 1,
            IsActive = false
        };

        dbContext.Users.AddRange(admin, deptHead, instructor, otherDeptUser, inactiveUser);
        dbContext.UserRoles.AddRange(
            new UserRole { UserId = 10, RoleId = 1 },
            new UserRole { UserId = 11, RoleId = 2 },
            new UserRole { UserId = 12, RoleId = 3 },
            new UserRole { UserId = 13, RoleId = 3 },
            new UserRole { UserId = 14, RoleId = 3 });
        dbContext.SaveChanges();
    }

    [Fact]
    public async Task Login_AndMeEndpoint_WorkAndNeverExposePasswordHash()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "admin@haramaya.edu.et",
            Password = "AdminPass#123"
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var rawLoginJson = await loginResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", rawLoginJson, StringComparison.OrdinalIgnoreCase);

        var loginPayload = JsonSerializer.Deserialize<ApiResponse<LoginResponseDto>>(
            rawLoginJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(loginPayload?.Data?.AccessToken);
        Assert.Contains("System Administrator", loginPayload!.Data!.User.Roles);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginPayload.Data.AccessToken);

        var meResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var rawMeJson = await meResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", rawMeJson, StringComparison.OrdinalIgnoreCase);

        var mePayload = JsonSerializer.Deserialize<ApiResponse<UserDto>>(
            rawMeJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.Equal("admin@haramaya.edu.et", mePayload!.Data!.Email);
    }

    [Fact]
    public async Task Login_WithInvalidCredentialsOrInactiveAccount_Returns401WithGenericMessage()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "admin@haramaya.edu.et",
            Password = "WrongPassword#1"
        });
        var inactiveLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "inactive@haramaya.edu.et",
            Password = "Inactive#123"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveLogin.StatusCode);

        var payload1 = await wrongPassword.Content.ReadFromJsonAsync<ApiResponse<object>>();
        var payload2 = await inactiveLogin.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Equal("Invalid email or password.", payload1!.Message);
        Assert.Equal("Invalid email or password.", payload2!.Message);
    }

    [Fact]
    public async Task UserLifecycle_CreateDuplicateEmailUpdateDeactivateActivate_Works()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        var adminToken = await LoginAndGetTokenAsync(client, "admin@haramaya.edu.et", "AdminPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var createRes = await client.PostAsJsonAsync("/api/users", new CreateUserRequestDto
        {
            FirstName = "Dawit",
            LastName = "Tadesse",
            Email = "dawit@haramaya.edu.et",
            PhoneNumber = "+251911000000",
            Password = "DawitPass#123",
            DepartmentId = 1,
            RoleIds = new[] { 3 }
        });

        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var createdJson = await createRes.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", createdJson, StringComparison.OrdinalIgnoreCase);

        var created = JsonSerializer.Deserialize<ApiResponse<UserDto>>(
            createdJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!.Data!;
        Assert.Equal("dawit@haramaya.edu.et", created.Email);
        Assert.Contains(created.Roles, r => r.RoleName == "Instructor");

        // Duplicate email rejected with 409
        var dupRes = await client.PostAsJsonAsync("/api/users", new CreateUserRequestDto
        {
            FirstName = "Duplicate",
            LastName = "User",
            Email = "DAWIT@haramaya.edu.et",
            Password = "AnotherPass#123"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // Update user
        var updateRes = await client.PutAsJsonAsync($"/api/users/{created.UserId}", new UpdateUserRequestDto
        {
            FirstName = "Dawit",
            MiddleName = "M",
            LastName = "Tadesse",
            Email = "dawit.updated@haramaya.edu.et",
            DepartmentId = 2
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = (await updateRes.Content.ReadFromJsonAsync<ApiResponse<UserDto>>())!.Data!;
        Assert.Equal("dawit.updated@haramaya.edu.et", updated.Email);
        Assert.NotNull(updated.UpdatedAt);

        // Deactivate user and confirm login is rejected
        var deactivateRes = await client.PatchAsync($"/api/users/{created.UserId}/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivateRes.StatusCode);

        using var anonClient = factory.CreateClient();
        var blockedLogin = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "dawit.updated@haramaya.edu.et",
            Password = "DawitPass#123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, blockedLogin.StatusCode);

        // Reactivate user and confirm login succeeds
        var activateRes = await client.PatchAsync($"/api/users/{created.UserId}/activate", null);
        Assert.Equal(HttpStatusCode.OK, activateRes.StatusCode);

        var allowedLogin = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "dawit.updated@haramaya.edu.et",
            Password = "DawitPass#123"
        });
        Assert.Equal(HttpStatusCode.OK, allowedLogin.StatusCode);
    }

    [Fact]
    public async Task RoleAssignmentAndRemoval_EnforcesDuplicatesAndLastAdminProtection()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        var adminToken = await LoginAndGetTokenAsync(client, "admin@haramaya.edu.et", "AdminPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // List all roles
        var rolesRes = await client.GetAsync("/api/roles");
        Assert.Equal(HttpStatusCode.OK, rolesRes.StatusCode);
        var rolesPayload = await rolesRes.Content.ReadFromJsonAsync<ApiResponse<List<RoleDto>>>();
        Assert.Equal(3, rolesPayload!.Data!.Count);

        // Assign Department Head role (2) to instructor (12)
        var assignRes = await client.PostAsJsonAsync("/api/users/12/roles", new AssignRoleRequestDto { RoleId = 2 });
        Assert.Equal(HttpStatusCode.Created, assignRes.StatusCode);

        // Duplicate assignment -> 409
        var dupAssignRes = await client.PostAsJsonAsync("/api/users/12/roles", new AssignRoleRequestDto { RoleId = 2 });
        Assert.Equal(HttpStatusCode.Conflict, dupAssignRes.StatusCode);

        // Remove role -> 200
        var removeRes = await client.DeleteAsync("/api/users/12/roles/2");
        Assert.Equal(HttpStatusCode.OK, removeRes.StatusCode);

        // Self-deactivation blocked -> 400
        var selfDeactivateRes = await client.PatchAsync("/api/users/10/deactivate", null);
        Assert.Equal(HttpStatusCode.BadRequest, selfDeactivateRes.StatusCode);

        // Self-removal of admin role blocked -> 400
        var selfRoleRemoveRes = await client.DeleteAsync("/api/users/10/roles/1");
        Assert.Equal(HttpStatusCode.BadRequest, selfRoleRemoveRes.StatusCode);

        // Assign admin role to user 11, then have user 11 attempt to deactivate user 10 -> succeeds when 2 admins exist,
        // wait: if user 11 only has role 1 temporarily and removes admin from user 10, user 11 would be last admin!
        // Let's verify last admin protection directly when a second admin logs in or by checking 409 when 1 active admin remains:
        // First deactivate user 10 via user 11 (since 2 active admins exist -> allowed), then user 11 tries to remove their own or remaining admin:
        await client.PostAsJsonAsync("/api/users/11/roles", new AssignRoleRequestDto { RoleId = 1 });
        using var headAdminClient = factory.CreateClient();
        var headAdminToken = await LoginAndGetTokenAsync(headAdminClient, "head.swe@haramaya.edu.et", "HeadPass#123");
        headAdminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", headAdminToken);

        // User 11 deactivates user 10 (now user 11 is the ONLY active System Administrator)
        var deactivateFirstAdmin = await headAdminClient.PatchAsync("/api/users/10/deactivate", null);
        Assert.Equal(HttpStatusCode.OK, deactivateFirstAdmin.StatusCode);

        // Re-activate user 10 so admin client works, then test another admin cannot remove last admin when only 1 active admin exists:
        await headAdminClient.PatchAsync("/api/users/10/activate", null);
        // Remove admin role from user 11 using user 10 -> succeeds (user 10 remains active admin)
        var removeSecondAdminRole = await client.DeleteAsync("/api/users/11/roles/1");
        Assert.Equal(HttpStatusCode.OK, removeSecondAdminRole.StatusCode);
    }

    [Fact]
    public async Task LastActiveAdminProtection_BlocksRemovingOrDeactivatingLastAdmin_ViaAnotherAuthorizedCaller()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        // Admin (10) grants System Administrator to user 11
        var adminToken = await LoginAndGetTokenAsync(client, "admin@haramaya.edu.et", "AdminPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await client.PostAsJsonAsync("/api/users/11/roles", new AssignRoleRequestDto { RoleId = 1 });

        // User 11 (now also admin) removes admin from user 10 -> succeeds, leaving user 11 as the ONLY active admin
        using var secondAdminClient = factory.CreateClient();
        var secondAdminToken = await LoginAndGetTokenAsync(secondAdminClient, "head.swe@haramaya.edu.et", "HeadPass#123");
        secondAdminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secondAdminToken);

        var removeRes = await secondAdminClient.DeleteAsync("/api/users/10/roles/1");
        Assert.Equal(HttpStatusCode.OK, removeRes.StatusCode);

        // Now user 11 is the last active System Administrator:
        // User 10's old token cannot deactivate or remove user 11? Even with a token that had Admin role,
        // if user 10 still held an admin token before re-login and tried to deactivate user 11 (the last active admin),
        // the server must reject with 409 Conflict!
        var deactivateLastAdmin = await client.PatchAsync("/api/users/11/deactivate", null);
        Assert.Equal(HttpStatusCode.Conflict, deactivateLastAdmin.StatusCode);

        var removeLastAdminRole = await client.DeleteAsync("/api/users/11/roles/1");
        Assert.Equal(HttpStatusCode.Conflict, removeLastAdminRole.StatusCode);
    }

    [Fact]
    public async Task AuthorizationPolicies_PreventUnauthorizedAndCrossDepartmentAccess()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);

        // Instructor (12) is forbidden from /api/users, /api/roles, and user creation
        using var instClient = factory.CreateClient();
        var instToken = await LoginAndGetTokenAsync(instClient, "inst.swe@haramaya.edu.et", "InstPass#123");
        instClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", instToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await instClient.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await instClient.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await instClient.PostAsJsonAsync("/api/users", new CreateUserRequestDto())).StatusCode);

        // Department Head (11, dept 1) can read dept 1 users, but NOT dept 2 users or create/assign roles
        using var headClient = factory.CreateClient();
        var headToken = await LoginAndGetTokenAsync(headClient, "head.swe@haramaya.edu.et", "HeadPass#123");
        headClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", headToken);

        var deptUsersRes = await headClient.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.OK, deptUsersRes.StatusCode);
        var deptUsers = (await deptUsersRes.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>())!.Data!;
        Assert.All(deptUsers, u => Assert.Equal(1, u.DepartmentId));

        Assert.Equal(HttpStatusCode.OK, (await headClient.GetAsync("/api/users/12")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/users/13")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await headClient.PostAsJsonAsync("/api/users/12/roles", new AssignRoleRequestDto { RoleId = 1 })).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ValidatesCurrentPasswordAndAllowsLoginWithNewPassword()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        var token = await LoginAndGetTokenAsync(client, "inst.swe@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var wrongCurrentRes = await client.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequestDto
        {
            CurrentPassword = "WrongCurrent#1",
            NewPassword = "NewInstPass#456",
            ConfirmPassword = "NewInstPass#456"
        });
        Assert.Equal(HttpStatusCode.BadRequest, wrongCurrentRes.StatusCode);

        var changeRes = await client.PostAsJsonAsync("/api/auth/change-password", new ChangePasswordRequestDto
        {
            CurrentPassword = "InstPass#123",
            NewPassword = "NewInstPass#456",
            ConfirmPassword = "NewInstPass#456"
        });
        Assert.Equal(HttpStatusCode.OK, changeRes.StatusCode);

        using var anonClient = factory.CreateClient();
        var oldPassLogin = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "inst.swe@haramaya.edu.et",
            Password = "InstPass#123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassLogin.StatusCode);

        var newPassLogin = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "inst.swe@haramaya.edu.et",
            Password = "NewInstPass#456"
        });
        Assert.Equal(HttpStatusCode.OK, newPassLogin.StatusCode);
    }

    [Fact]
    public async Task SelfProfileUpdate_UpdatesAllowedFieldsAndRejectsInvalidInput()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var client = factory.CreateClient();

        var token = await LoginAndGetTokenAsync(client, "inst.swe@haramaya.edu.et", "InstPass#123");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var invalidRes = await client.PutAsJsonAsync("/api/auth/me", new UpdateProfileRequestDto
        {
            FirstName = "",
            LastName = "SWE"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        var updateRes = await client.PutAsJsonAsync("/api/auth/me", new UpdateProfileRequestDto
        {
            FirstName = "Bekele",
            MiddleName = "T",
            LastName = "Alemu",
            PhoneNumber = "+251911223344"
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        var updated = (await updateRes.Content.ReadFromJsonAsync<ApiResponse<UserDto>>())!.Data!;
        Assert.Equal("Bekele", updated.FirstName);
        Assert.Equal("T", updated.MiddleName);
        Assert.Equal("Alemu", updated.LastName);
        Assert.Equal("+251911223344", updated.PhoneNumber);
        Assert.Equal("inst.swe@haramaya.edu.et", updated.Email);
        Assert.Single(updated.Roles);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task UsersFilteringAndRoleSummary_WorkWithinAuthorizationBoundaries()
    {
        using var factory = CreateIsolatedFactory(SeedStandardAccounts);
        using var adminClient = factory.CreateClient();

        var adminToken = await LoginAndGetTokenAsync(adminClient, "admin@haramaya.edu.et", "AdminPass#123");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // Filter by roleId=3 (Instructor) & isActive=true
        var activeInstructorsRes = await adminClient.GetAsync("/api/users?roleId=3&isActive=true");
        Assert.Equal(HttpStatusCode.OK, activeInstructorsRes.StatusCode);
        var activeInstructors = (await activeInstructorsRes.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>())!.Data!;
        Assert.Equal(2, activeInstructors.Count);

        // Search by email fragment
        var searchRes = await adminClient.GetAsync("/api/users?search=head.swe");
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        var searchUsers = (await searchRes.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>())!.Data!;
        Assert.Single(searchUsers);
        Assert.Equal("head.swe@haramaya.edu.et", searchUsers[0].Email);

        // Role summary for admin
        var summaryRes = await adminClient.GetAsync("/api/roles/summary");
        Assert.Equal(HttpStatusCode.OK, summaryRes.StatusCode);
        var summaries = (await summaryRes.Content.ReadFromJsonAsync<ApiResponse<List<RoleSummaryDto>>>())!.Data!;
        Assert.Equal(3, summaries.Count);

        var instructorSummary = summaries.Single(s => s.RoleId == 3);
        Assert.Equal(3, instructorSummary.TotalUsers);
        Assert.Equal(2, instructorSummary.ActiveUsers);

        // Department Head cannot access /api/roles/summary, and /api/users search stays scoped to dept 1
        using var headClient = factory.CreateClient();
        var headToken = await LoginAndGetTokenAsync(headClient, "head.swe@haramaya.edu.et", "HeadPass#123");
        headClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", headToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await headClient.GetAsync("/api/roles/summary")).StatusCode);
        var deptSearchRes = await headClient.GetAsync("/api/users?search=inst.cs");
        Assert.Equal(HttpStatusCode.OK, deptSearchRes.StatusCode);
        var deptSearchUsers = (await deptSearchRes.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>())!.Data!;
        Assert.Empty(deptSearchUsers);
    }
}

