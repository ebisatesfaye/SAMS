using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Validators;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class DepartmentHeadService : IDepartmentHeadService
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ICollegeRepository _collegeRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DepartmentHeadService(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        ICollegeRepository collegeRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _collegeRepository = collegeRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyCollection<DepartmentHeadAssignmentDto>> GetDepartmentHeadsAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllWithRolesAsync(cancellationToken: cancellationToken);
        var departments = (await _departmentRepository.GetAllAsync(cancellationToken: cancellationToken))
            .ToDictionary(d => d.DepartmentId);

        return users
            .Where(u => u.UserRoles.Any(ur =>
                string.Equals(ur.Role.RoleName, SystemRole.DepartmentHead, StringComparison.OrdinalIgnoreCase)))
            .Select(u =>
            {
                DepartmentDto? dept = u.DepartmentId.HasValue && departments.TryGetValue(u.DepartmentId.Value, out var found)
                    ? found
                    : null;

                return new DepartmentHeadAssignmentDto
                {
                    UserId = u.UserId,
                    FullName = string.Join(" ", new[] { u.FirstName, u.MiddleName, u.LastName }
                        .Where(s => !string.IsNullOrWhiteSpace(s))),
                    Email = u.Email,
                    IsActive = u.IsActive,
                    DepartmentId = u.DepartmentId,
                    DepartmentCode = dept?.DepartmentCode,
                    DepartmentName = dept?.DepartmentName,
                    CollegeName = dept?.CollegeName
                };
            })
            .ToArray();
    }

    public async Task<DepartmentHeadAssignmentDto> AssignDepartmentHeadAsync(
        AssignDepartmentHeadRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var errors = AdminRequestValidator.ValidateDepartmentHeadAssignment(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var user = await _userRepository.GetByIdWithRolesAsync(request.UserId, asTracking: true, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        if (!user.IsActive)
        {
            throw new AppException("Cannot assign an inactive user as Department Head.", 400);
        }

        var hasDeptHeadRole = user.UserRoles.Any(ur =>
            string.Equals(ur.Role.RoleName, SystemRole.DepartmentHead, StringComparison.OrdinalIgnoreCase));

        if (!hasDeptHeadRole)
        {
            throw new AppException(
                "Selected user must hold the Department Head role before being assigned to a department.",
                400);
        }

        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            asTracking: false,
            cancellationToken);
        if (department is null)
        {
            throw new AppException("Department not found.", 404);
        }

        if (!department.IsActive)
        {
            throw new AppException("Cannot assign a Department Head to an inactive department.", 400);
        }

        user.DepartmentId = department.DepartmentId;
        user.UpdatedAt = _dateTimeProvider.UtcNow;
        await _userRepository.SaveChangesAsync(cancellationToken);

        var college = await _collegeRepository.GetByIdAsync(department.CollegeId, asTracking: false, cancellationToken);

        return new DepartmentHeadAssignmentDto
        {
            UserId = user.UserId,
            FullName = string.Join(" ", new[] { user.FirstName, user.MiddleName, user.LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s))),
            Email = user.Email,
            IsActive = user.IsActive,
            DepartmentId = department.DepartmentId,
            DepartmentCode = department.DepartmentCode,
            DepartmentName = department.DepartmentName,
            CollegeName = college?.CollegeName
        };
    }

    public async Task<DepartmentHeadAssignmentDto> UnassignDepartmentHeadAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: true, cancellationToken);
        if (user is null)
        {
            throw new AppException("User not found.", 404);
        }

        var hasDeptHeadRole = user.UserRoles.Any(ur =>
            string.Equals(ur.Role.RoleName, SystemRole.DepartmentHead, StringComparison.OrdinalIgnoreCase));
        if (!hasDeptHeadRole)
        {
            throw new AppException("User does not hold the Department Head role.", 400);
        }

        user.DepartmentId = null;
        user.UpdatedAt = _dateTimeProvider.UtcNow;
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new DepartmentHeadAssignmentDto
        {
            UserId = user.UserId,
            FullName = string.Join(" ", new[] { user.FirstName, user.MiddleName, user.LastName }
                .Where(s => !string.IsNullOrWhiteSpace(s))),
            Email = user.Email,
            IsActive = user.IsActive,
            DepartmentId = null
        };
    }
}

