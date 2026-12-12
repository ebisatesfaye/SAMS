using SAMS.Application.DTOs;
using SAMS.Core.Entities;

namespace SAMS.Application.Mappings;

public static class AuthMappings
{
    public static UserSummaryDto ToSummary(this User user) =>
        new()
        {
            UserId = user.UserId,
            FirstName = user.FirstName,
            MiddleName = user.MiddleName,
            LastName = user.LastName,
            Email = user.Email,
            DepartmentId = user.DepartmentId,
            Roles = user.UserRoles
                .Select(ur => ur.Role.RoleName)
                .Distinct()
                .ToArray()
        };
}
