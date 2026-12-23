using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence;

public static class DbSeeder
{
    private const string SeedDataResourceName = "SAMS.Infrastructure.Persistence.SeedData.json";
    private const int GeneratedStudentsPerDepartment = 10;

    private static readonly (string Suffix, string Prefix, int CreditHours)[] GeneratedCourseDefinitions =
    [
        ("101", "Introduction to", 3),
        ("201", "Foundations of", 3),
        ("301", "Applied", 4)
    ];

    private static readonly string[] InitialRoles =
    [
        SystemRole.SystemAdministrator,
        SystemRole.DepartmentHead,
        SystemRole.Instructor
    ];

    private static readonly string[] GeneratedFirstNames =
    [
        "Abel", "Hana", "Dawit", "Selam", "Bereket",
        "Meron", "Nahom", "Rahel", "Fitsum", "Kalkidan"
    ];

    private static readonly string[] GeneratedLastNames =
    [
        "Tadesse", "Bekele", "Alemu", "Kebede", "Tesfaye",
        "Worku", "Mohammed", "Lemma", "Abebe", "Getachew"
    ];

    private static readonly JsonSerializerOptions SeedDataJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task SeedRolesAsync(SAMSDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var existingRoles = await dbContext.Roles
            .Select(r => r.RoleName)
            .ToListAsync(cancellationToken);

        var missingRoles = InitialRoles
            .Where(roleName => !existingRoles.Contains(roleName, StringComparer.OrdinalIgnoreCase))
            .Select(roleName => new Role { RoleName = roleName })
            .ToArray();

        if (missingRoles.Length > 0)
        {
            await dbContext.Roles.AddRangeAsync(missingRoles, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public static async Task SeedReferenceDataAsync(
        SAMSDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var seedData = await LoadSeedDataAsync(cancellationToken);
        if (seedData.Colleges.Count == 0)
        {
            throw new InvalidOperationException("The seed data file does not contain any colleges.");
        }

        await SeedRolesAsync(dbContext, cancellationToken);

        var now = DateTime.UtcNow;
        var collegesByCode = await dbContext.Colleges
            .ToDictionaryAsync(c => c.CollegeCode, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var collegeData in seedData.Colleges)
        {
            if (!collegesByCode.ContainsKey(collegeData.Code))
            {
                var college = new College
                {
                    CollegeCode = collegeData.Code,
                    CollegeName = collegeData.Name,
                    CreatedAt = now
                };
                dbContext.Colleges.Add(college);
                collegesByCode.Add(collegeData.Code, college);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var seededDepartments = new List<(SeedDepartment Data, Department Entity)>();
        var existingDepartments = await dbContext.Departments.ToListAsync(cancellationToken);
        foreach (var collegeData in seedData.Colleges)
        {
            var college = collegesByCode[collegeData.Code];
            foreach (var departmentData in collegeData.Departments)
            {
                var department = existingDepartments.FirstOrDefault(d =>
                    d.CollegeId == college.CollegeId &&
                    string.Equals(d.DepartmentCode, departmentData.Code, StringComparison.OrdinalIgnoreCase));

                if (department is null)
                {
                    department = new Department
                    {
                        CollegeId = college.CollegeId,
                        DepartmentCode = departmentData.Code,
                        DepartmentName = departmentData.Name,
                        CreatedAt = now
                    };
                    dbContext.Departments.Add(department);
                    existingDepartments.Add(department);
                }

                seededDepartments.Add((departmentData, department));
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var today = DateOnly.FromDateTime(now);
        var academicYearStart = today.Month >= 9 ? today.Year : today.Year - 1;
        var academicYearName = $"{academicYearStart}/{academicYearStart + 1}";
        var academicYear = await dbContext.AcademicYears
            .SingleOrDefaultAsync(y => y.YearName == academicYearName, cancellationToken);

        if (academicYear is null)
        {
            academicYear = new AcademicYear
            {
                YearName = academicYearName,
                StartDate = new DateOnly(academicYearStart, 9, 1),
                EndDate = new DateOnly(academicYearStart + 1, 8, 31),
                IsCurrent = true,
                CreatedAt = now
            };
            dbContext.AcademicYears.Add(academicYear);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var seededDepartmentIds = seededDepartments
            .Select(d => d.Entity.DepartmentId)
            .Distinct()
            .ToArray();
        var batches = await dbContext.Batches
            .Where(b => b.AcademicYearId == academicYear.AcademicYearId &&
                        seededDepartmentIds.Contains(b.DepartmentId) &&
                        b.BatchName == academicYearName)
            .ToListAsync(cancellationToken);
        var batchesByDepartment = batches.ToDictionary(b => b.DepartmentId);

        foreach (var department in seededDepartments.Select(d => d.Entity).DistinctBy(d => d.DepartmentId))
        {
            if (!batchesByDepartment.ContainsKey(department.DepartmentId))
            {
                var batch = new Batch
                {
                    DepartmentId = department.DepartmentId,
                    AcademicYearId = academicYear.AcademicYearId,
                    BatchName = academicYearName,
                    CreatedAt = now
                };
                dbContext.Batches.Add(batch);
                batchesByDepartment.Add(department.DepartmentId, batch);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var batchIds = batchesByDepartment.Values.Select(b => b.BatchId).ToArray();
        var sections = await dbContext.Sections
            .Where(s => batchIds.Contains(s.BatchId) && s.SectionName == "A")
            .ToDictionaryAsync(s => s.BatchId, cancellationToken);

        foreach (var batch in batchesByDepartment.Values)
        {
            if (!sections.ContainsKey(batch.BatchId))
            {
                var section = new Section
                {
                    BatchId = batch.BatchId,
                    SectionName = "A"
                };
                dbContext.Sections.Add(section);
                sections.Add(batch.BatchId, section);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var existingCourseKeys = (await dbContext.Courses
                .Where(c => seededDepartmentIds.Contains(c.DepartmentId))
                .Select(c => new { c.DepartmentId, c.CourseCode })
                .ToListAsync(cancellationToken))
            .Select(c => $"{c.DepartmentId}:{c.CourseCode.ToUpperInvariant()}")
            .ToHashSet(StringComparer.Ordinal);

        foreach (var (departmentData, department) in seededDepartments)
        {
            foreach (var definition in GeneratedCourseDefinitions)
            {
                var courseCode = $"{departmentData.Code}{definition.Suffix}";
                var key = $"{department.DepartmentId}:{courseCode.ToUpperInvariant()}";
                if (existingCourseKeys.Add(key))
                {
                    dbContext.Courses.Add(new Course
                    {
                        DepartmentId = department.DepartmentId,
                        CourseCode = courseCode,
                        CourseTitle = $"{definition.Prefix} {departmentData.Name}",
                        CreditHours = definition.CreditHours
                    });
                }
            }
        }

        var existingStudentNumbers = (await dbContext.Students
                .Select(s => s.StudentNumber)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var departmentIndex = 0;
        foreach (var (departmentData, department) in seededDepartments
                     .DistinctBy(d => d.Entity.DepartmentId))
        {
            var section = sections[batchesByDepartment[department.DepartmentId].BatchId];
            for (var index = 0; index < GeneratedStudentsPerDepartment; index++)
            {
                var studentNumber = $"DEMO-{academicYearStart}-{departmentData.Code}-{index + 1:D3}";
                if (existingStudentNumbers.Add(studentNumber))
                {
                    dbContext.Students.Add(new Student
                    {
                        StudentNumber = studentNumber,
                        FirstName = GeneratedFirstNames[(departmentIndex + index) % GeneratedFirstNames.Length],
                        LastName = GeneratedLastNames[(departmentIndex + index) % GeneratedLastNames.Length],
                        SectionId = section.SectionId,
                        EnrollmentDate = academicYear.StartDate
                    });
                }
            }

            departmentIndex++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Development-only bootstrapper that creates an initial System Administrator from
    /// local User Secrets / environment variables when no active System Administrator exists yet.
    /// </summary>
    public static async Task<bool> SeedDevelopmentAdminIfConfiguredAsync(
        SAMSDbContext dbContext,
        IPasswordHasher passwordHasher,
        string? email,
        string? password,
        string? firstName = null,
        string? lastName = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        await SeedRolesAsync(dbContext, cancellationToken);

        var hasActiveAdmin = await dbContext.UserRoles
            .AnyAsync(
                ur => ur.User.IsActive && ur.Role.RoleName == SystemRole.SystemAdministrator,
                cancellationToken);

        if (hasActiveAdmin)
        {
            return false;
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
        {
            return false;
        }

        var adminRole = await dbContext.Roles
            .FirstAsync(r => r.RoleName == SystemRole.SystemAdministrator, cancellationToken);

        var now = DateTime.UtcNow;
        var adminUser = new User
        {
            FirstName = string.IsNullOrWhiteSpace(firstName) ? "System" : firstName.Trim(),
            LastName = string.IsNullOrWhiteSpace(lastName) ? "Administrator" : lastName.Trim(),
            Email = normalizedEmail,
            PasswordHash = passwordHasher.HashPassword(password),
            DepartmentId = null,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = null,
            UserRoles =
            [
                new UserRole
                {
                    RoleId = adminRole.RoleId,
                    AssignedAt = now
                }
            ]
        };

        await dbContext.Users.AddAsync(adminUser, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Development-only helper that idempotently creates a user with the specified role
    /// (and an Instructor profile when the role is Instructor), using an existing department.
    /// </summary>
    public static async Task<bool> SeedDevelopmentUserIfConfiguredAsync(
        SAMSDbContext dbContext,
        IPasswordHasher passwordHasher,
        string roleName,
        string? email,
        string? password,
        string defaultFirstName,
        string defaultLastName,
        string? firstName = null,
        string? lastName = null,
        string? departmentCode = null,
        string? employeeNumber = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        await SeedRolesAsync(dbContext, cancellationToken);

        var role = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.RoleName == roleName, cancellationToken)
            ?? throw new InvalidOperationException($"Role '{roleName}' does not exist.");

        var department = !string.IsNullOrWhiteSpace(departmentCode)
            ? await dbContext.Departments
                .OrderBy(d => d.DepartmentId)
                .FirstOrDefaultAsync(d => d.DepartmentCode == departmentCode.Trim(), cancellationToken)
            : null;

        department ??= await dbContext.Departments
            .OrderBy(d => d.DepartmentId)
            .FirstOrDefaultAsync(cancellationToken);

        if (department is null)
        {
            throw new InvalidOperationException("Cannot seed department-scoped user because no departments exist.");
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        var user = await dbContext.Users
            .Include(u => u.UserRoles)
            .Include(u => u.Instructor)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        var created = false;
        if (user is null)
        {
            user = new User
            {
                FirstName = string.IsNullOrWhiteSpace(firstName) ? defaultFirstName : firstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(lastName) ? defaultLastName : lastName.Trim(),
                Email = normalizedEmail,
                PasswordHash = passwordHasher.HashPassword(password),
                DepartmentId = department.DepartmentId,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = null,
                UserRoles =
                [
                    new UserRole
                    {
                        RoleId = role.RoleId,
                        AssignedAt = now
                    }
                ]
            };

            await dbContext.Users.AddAsync(user, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            created = true;
        }
        else if (!user.UserRoles.Any(ur => ur.RoleId == role.RoleId))
        {
            dbContext.UserRoles.Add(new UserRole
            {
                UserId = user.UserId,
                RoleId = role.RoleId,
                AssignedAt = now
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (string.Equals(roleName, SystemRole.Instructor, StringComparison.OrdinalIgnoreCase) &&
            user.Instructor is null)
        {
            var empNo = string.IsNullOrWhiteSpace(employeeNumber)
                ? $"DEV-INST-{user.UserId:D3}"
                : employeeNumber.Trim();

            dbContext.Instructors.Add(new Instructor
            {
                UserId = user.UserId,
                EmployeeNumber = empNo,
                DepartmentId = user.DepartmentId ?? department.DepartmentId,
                HireDate = DateOnly.FromDateTime(now),
                IsActive = true
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private static async Task<SeedData> LoadSeedDataAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(DbSeeder).Assembly;
        await using var stream = assembly.GetManifestResourceStream(SeedDataResourceName)
            ?? throw new InvalidOperationException($"Embedded seed data resource '{SeedDataResourceName}' was not found.");

        return await JsonSerializer.DeserializeAsync<SeedData>(stream, SeedDataJsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("The embedded seed data file is empty or invalid.");
    }

    private sealed class SeedData
    {
        [JsonPropertyName("colleges")]
        public List<SeedCollege> Colleges { get; set; } = [];
    }

    private sealed class SeedCollege
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("departments")]
        public List<SeedDepartment> Departments { get; set; } = [];
    }

    private sealed class SeedDepartment
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
