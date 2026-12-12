using Microsoft.EntityFrameworkCore;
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
}

