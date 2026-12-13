using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Mappings;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UserService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordHasher passwordHasher,
        IDateTimeProvider dateTimeProvider)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHasher = passwordHasher;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyCollection<UserDto>> GetAllUsersAsync(
        int? departmentScopeId = null,
        string? search = null,
        int? roleId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllWithRolesAsync(
            departmentScopeId,
            search,
            roleId,
            isActive,
            cancellationToken);
        return users.Select(u => u.ToDto()).ToArray();
    }

    public async Task<UserDto> GetUserByIdAsync(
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
            throw new AppException("You do not have permission to access users outside your department.", 403);
        }

        return user.ToDto();
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = UserRequestValidator.ValidateCreate(request);
        if (validationErrors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, validationErrors);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken: cancellationToken))
        {
            throw new AppException("A user with this email address already exists.", 409);
        }

        if (request.DepartmentId.HasValue
            && !await _userRepository.DepartmentExistsAsync(request.DepartmentId.Value, cancellationToken))
        {
            throw new AppException("The specified department does not exist.", 400);
        }

        var distinctRoleIds = request.RoleIds?.Distinct().ToArray() ?? Array.Empty<int>();
        if (distinctRoleIds.Length > 0)
        {
            var validRoles = await _roleRepository.GetByIdsAsync(distinctRoleIds, cancellationToken);
            if (validRoles.Count != distinctRoleIds.Length)
            {
                throw new AppException("One or more specified roles are invalid.", 400);
            }
        }

        var now = _dateTimeProvider.UtcNow;
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim(),
            LastName = request.LastName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            DepartmentId = request.DepartmentId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = null,
            UserRoles = distinctRoleIds
                .Select(roleId => new UserRole
                {
                    RoleId = roleId,
                    AssignedAt = now
                })
                .ToList()
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var createdUser = await _userRepository.GetByIdWithRolesAsync(user.UserId, asTracking: false, cancellationToken);
        return createdUser!.ToDto();
    }

    public async Task<UserDto> UpdateUserAsync(
        int userId,
        UpdateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validationErrors = UserRequestValidator.ValidateUpdate(request);
        if (validationErrors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, validationErrors);
        }

        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: true, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, excludeUserId: userId, cancellationToken))
        {
            throw new AppException("A user with this email address already exists.", 409);
        }

        if (request.DepartmentId.HasValue
            && !await _userRepository.DepartmentExistsAsync(request.DepartmentId.Value, cancellationToken))
        {
            throw new AppException("The specified department does not exist.", 400);
        }

        user.FirstName = request.FirstName.Trim();
        user.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        user.LastName = request.LastName.Trim();
        user.Email = normalizedEmail;
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        user.DepartmentId = request.DepartmentId;
        user.UpdatedAt = _dateTimeProvider.UtcNow;

        await _userRepository.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }

    public async Task<UserDto> ActivateUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: true, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        if (!user.IsActive)
        {
            user.IsActive = true;
            user.UpdatedAt = _dateTimeProvider.UtcNow;
            await _userRepository.SaveChangesAsync(cancellationToken);
        }

        return user.ToDto();
    }

    public async Task<UserDto> DeactivateUserAsync(
        int userId,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: true, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        if (userId == actingUserId)
        {
            throw new AppException("You cannot deactivate your own account.", 400);
        }

        if (user.IsActive)
        {
            var isAdmin = user.UserRoles.Any(ur =>
                string.Equals(ur.Role.RoleName, SystemRole.SystemAdministrator, StringComparison.OrdinalIgnoreCase));

            if (isAdmin)
            {
                var activeAdminCount = await _userRepository.CountActiveUsersInRoleAsync(
                    SystemRole.SystemAdministrator,
                    cancellationToken);

                if (activeAdminCount <= 1)
                {
                    throw new AppException("Cannot deactivate the last active System Administrator.", 409);
                }
            }

            user.IsActive = false;
            user.UpdatedAt = _dateTimeProvider.UtcNow;
            await _userRepository.SaveChangesAsync(cancellationToken);
        }

        return user.ToDto();
    }
}

