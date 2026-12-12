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

    public static UserDto ToDto(this User user) =>
        new()
        {
            UserId = user.UserId,
            FirstName = user.FirstName,
            MiddleName = user.MiddleName,
            LastName = user.LastName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Roles = user.UserRoles
                .OrderBy(ur => ur.RoleId)
                .Select(ur => new RoleDto
                {
                    RoleId = ur.RoleId,
                    RoleName = ur.Role.RoleName
                })
                .ToArray()
        };
}
