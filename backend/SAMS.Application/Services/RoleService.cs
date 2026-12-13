using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RoleService(
        IRoleRepository roleRepository,
        IUserRepository userRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _roleRepository = roleRepository;
        _userRepository = userRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyCollection<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.GetAllAsync(cancellationToken);
        return roles
            .Select(r => new RoleDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName
            })
            .ToArray();
    }

    public async Task<IReadOnlyCollection<RoleSummaryDto>> GetRoleSummariesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _roleRepository.GetSummariesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<UserRoleDto>> GetUserRolesAsync(
        int userId,
        int? departmentScopeId = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: false, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        if (departmentScopeId.HasValue && user.DepartmentId != departmentScopeId.Value)
        {
            throw new AppException("You do not have permission to view roles for users outside your department.", 403);
        }

        var assignments = await _roleRepository.GetUserRolesAsync(userId, cancellationToken);
        return assignments
            .Select(ur => new UserRoleDto
            {
                RoleId = ur.RoleId,
                RoleName = ur.Role.RoleName,
                AssignedAt = ur.AssignedAt
            })
            .ToArray();
    }

    public async Task<IReadOnlyCollection<UserRoleDto>> AssignRoleToUserAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        if (roleId <= 0)
        {
            throw new AppException("RoleId must be a positive integer.", 400);
        }

        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: false, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        var role = await _roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null)
        {
            throw new AppException("The specified role does not exist.", 404);
        }

        var existing = await _roleRepository.GetUserRoleAsync(userId, roleId, cancellationToken);
        if (existing is not null)
        {
            throw new AppException("This role is already assigned to the user.", 409);
        }

        await _roleRepository.AddUserRoleAsync(
            new UserRole
            {
                UserId = userId,
                RoleId = roleId,
                AssignedAt = _dateTimeProvider.UtcNow
            },
            cancellationToken);

        await _roleRepository.SaveChangesAsync(cancellationToken);

        return await GetUserRolesAsync(userId, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyCollection<UserRoleDto>> RemoveRoleFromUserAsync(
        int userId,
        int roleId,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (roleId <= 0)
        {
            throw new AppException("RoleId must be a positive integer.", 400);
        }

        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: false, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        var assignment = await _roleRepository.GetUserRoleAsync(userId, roleId, cancellationToken);
        if (assignment is null)
        {
            throw new AppException("The specified role is not assigned to this user.", 404);
        }

        var role = await _roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is not null
            && string.Equals(role.RoleName, SystemRole.SystemAdministrator, StringComparison.OrdinalIgnoreCase))
        {
            if (userId == actingUserId)
            {
                throw new AppException("You cannot remove your own System Administrator role.", 400);
            }

            if (user.IsActive)
            {
                var activeAdminCount = await _userRepository.CountActiveUsersInRoleAsync(
                    SystemRole.SystemAdministrator,
                    cancellationToken);

                if (activeAdminCount <= 1)
                {
                    throw new AppException(
                        "Cannot remove the System Administrator role from the last active System Administrator.",
                        409);
                }
            }
        }

        _roleRepository.RemoveUserRole(assignment);
        await _roleRepository.SaveChangesAsync(cancellationToken);

        return await GetUserRolesAsync(userId, cancellationToken: cancellationToken);
    }
}
