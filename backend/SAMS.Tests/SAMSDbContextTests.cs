using Microsoft.EntityFrameworkCore;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Infrastructure.Authentication;
using SAMS.Infrastructure.Persistence;
using Xunit;

namespace SAMS.Tests;

public sealed class SAMSDbContextTests
{
    private static SAMSDbContext CreateMySqlConfiguredContext()
    {
        var options = new DbContextOptionsBuilder<SAMSDbContext>()
            .UseMySql(
                "Server=localhost;Port=3306;Database=sams_db;User=sams_user;Password=placeholder;",
                new MySqlServerVersion(new Version(8, 0, 36)))
            .Options;

        return new SAMSDbContext(options);
    }

    [Fact]
    public void Model_ContainsExactly19ApprovedEntities_AndNoDescriptionProperty()
    {
        using var dbContext = CreateMySqlConfiguredContext();
        var entityTypes = dbContext.Model.GetEntityTypes().ToList();

        Assert.Equal(19, entityTypes.Count);

        foreach (var entityType in entityTypes)
        {
            Assert.Null(entityType.FindProperty("Description"));
        }
    }

    [Fact]
    public void Model_EnforcesApprovedKeysAndForeignKeyDesignDecisions()
    {
        using var dbContext = CreateMySqlConfiguredContext();

        var userRoleType = dbContext.Model.FindEntityType(typeof(UserRole))!;
        Assert.Equal(
            new[] { "UserId", "RoleId" },
            userRoleType.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray());

        var coiType = dbContext.Model.FindEntityType(typeof(CourseOfferingInstructor))!;
        Assert.Equal(
            new[] { "CourseOfferingId", "InstructorId" },
            coiType.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray());

        var studentType = dbContext.Model.FindEntityType(typeof(Student))!;
        Assert.NotNull(studentType.FindProperty("SectionId"));
        Assert.Null(studentType.FindProperty("UserId"));
        Assert.Null(studentType.FindProperty("BatchId"));

        var offeringType = dbContext.Model.FindEntityType(typeof(CourseOffering))!;
        Assert.Null(offeringType.FindProperty("BatchId"));

        var attendanceRecordType = dbContext.Model.FindEntityType(typeof(AttendanceRecord))!;
        Assert.NotNull(attendanceRecordType.FindProperty("EnrollmentId"));
        Assert.Null(attendanceRecordType.FindProperty("StudentId"));

        var instructorType = dbContext.Model.FindEntityType(typeof(Instructor))!;
        Assert.Contains(
            instructorType.GetIndexes(),
            idx => idx.IsUnique && idx.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId" }));
    }

    [Fact]
    public async Task InMemoryDatabase_SeedsApprovedInitialRoles()
    {
        var options = new DbContextOptionsBuilder<SAMSDbContext>()
            .UseInMemoryDatabase($"SAMS_Roles_{Guid.NewGuid()}")
            .Options;

        await using var dbContext = new SAMSDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var roleNames = await dbContext.Roles
            .Select(r => r.RoleName)
            .OrderBy(r => r)
            .ToListAsync();

        Assert.Equal(3, roleNames.Count);
        Assert.Contains(SystemRole.SystemAdministrator, roleNames);
        Assert.Contains(SystemRole.DepartmentHead, roleNames);
        Assert.Contains(SystemRole.Instructor, roleNames);
    }

    [Fact]
    public async Task SeedReferenceDataAsync_ImportsAndGeneratesDataIdempotently()
    {
        var options = new DbContextOptionsBuilder<SAMSDbContext>()
            .UseInMemoryDatabase($"SAMS_ReferenceSeed_{Guid.NewGuid()}")
            .Options;

        await using var dbContext = new SAMSDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        await DbSeeder.SeedReferenceDataAsync(dbContext);

        var seededCollege = await dbContext.Colleges
            .SingleAsync(c => c.CollegeCode == "CCI");
        var seededDepartment = await dbContext.Departments
            .SingleAsync(d => d.CollegeId == seededCollege.CollegeId && d.DepartmentCode == "SWE");
        var departmentCount = await dbContext.Departments.CountAsync();
        var courseCount = await dbContext.Courses.CountAsync();
        var studentCount = await dbContext.Students.CountAsync();
        var seededDepartmentIds = await dbContext.Departments
            .Select(d => d.DepartmentId)
            .ToListAsync();

        Assert.True(departmentCount > 0);
        Assert.Equal(departmentCount * 3, courseCount);
        Assert.Equal(departmentCount * 10, studentCount);
        Assert.Contains(
            await dbContext.Courses.ToListAsync(),
            course => course.DepartmentId == seededDepartment.DepartmentId &&
                      course.CourseCode == "SWE101" &&
                      course.CourseTitle == "Introduction to Software Engineering");
        Assert.Contains(
            await dbContext.Students.Include(s => s.Section).ThenInclude(s => s.Batch).ToListAsync(),
            student => student.StudentNumber.StartsWith("DEMO-") &&
                       student.Section.Batch.DepartmentId == seededDepartment.DepartmentId);
        Assert.All(
            await dbContext.Courses.ToListAsync(),
            course => Assert.Contains(course.DepartmentId, seededDepartmentIds));
        Assert.All(
            await dbContext.Students.Include(s => s.Section).ThenInclude(s => s.Batch).ToListAsync(),
            student => Assert.Contains(student.Section.Batch.DepartmentId, seededDepartmentIds));

        await DbSeeder.SeedReferenceDataAsync(dbContext);

        Assert.Equal(courseCount, await dbContext.Courses.CountAsync());
        Assert.Equal(studentCount, await dbContext.Students.CountAsync());
        Assert.Equal(1, await dbContext.Colleges.CountAsync(c => c.CollegeCode == "CCI"));
    }

    [Fact]
    public async Task SeedDevelopmentAdminIfConfiguredAsync_CreatesAdminIdempotently()
    {
        var options = new DbContextOptionsBuilder<SAMSDbContext>()
            .UseInMemoryDatabase($"SAMS_DevAdminSeed_{Guid.NewGuid()}")
            .Options;

        await using var dbContext = new SAMSDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var hasher = new AspNetCorePasswordHasher();

        var notConfigured = await DbSeeder.SeedDevelopmentAdminIfConfiguredAsync(dbContext, hasher, null, null);
        Assert.False(notConfigured);

        var firstRun = await DbSeeder.SeedDevelopmentAdminIfConfiguredAsync(
            dbContext,
            hasher,
            "admin@haramaya.edu.et",
            "DevAdmin#2026");
        Assert.True(firstRun);

        var secondRun = await DbSeeder.SeedDevelopmentAdminIfConfiguredAsync(
            dbContext,
            hasher,
            "another@haramaya.edu.et",
            "Another#2026");
        Assert.False(secondRun);

        var seededAdmin = await dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .SingleAsync();

        Assert.Equal("admin@haramaya.edu.et", seededAdmin.Email);
        Assert.True(hasher.VerifyPassword("DevAdmin#2026", seededAdmin.PasswordHash));
        Assert.Contains(seededAdmin.UserRoles, ur => ur.Role.RoleName == SystemRole.SystemAdministrator);
    }
}

