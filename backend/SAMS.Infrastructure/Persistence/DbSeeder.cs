using Microsoft.EntityFrameworkCore;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence;

public static class DbSeeder
{
    private static readonly string[] InitialRoles =
    [
        SystemRole.SystemAdministrator,
        SystemRole.DepartmentHead,
        SystemRole.Instructor
    ];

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
}
