using SAMS.Application.DTOs;
using SAMS.Core.DTOs;
using SAMS.Core.Entities;

namespace SAMS.Application.Interfaces;

public interface IHealthService
{
    Task<HealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> GetCurrentProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<IReadOnlyCollection<UserDto>> GetAllUsersAsync(
        int? departmentScopeId = null,
        CancellationToken cancellationToken = default);
    Task<UserDto> GetUserByIdAsync(
        int userId,
        int? departmentScopeId = null,
        CancellationToken cancellationToken = default);
    Task<UserDto> CreateUserAsync(CreateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateUserAsync(int userId, UpdateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> ActivateUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserDto> DeactivateUserAsync(int userId, int actingUserId, CancellationToken cancellationToken = default);
}

public interface IRoleService
{
    Task<IReadOnlyCollection<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRoleDto>> GetUserRolesAsync(
        int userId,
        int? departmentScopeId = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRoleDto>> AssignRoleToUserAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRoleDto>> RemoveRoleFromUserAsync(
        int userId,
        int roleId,
        int actingUserId,
        CancellationToken cancellationToken = default);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(UserSummaryDto user);
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string storedHash);
}

public interface IUserRepository
{
    Task<User?> GetByIdWithRolesAsync(int userId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<User>> GetAllWithRolesAsync(int? departmentId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<int> CountActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IRoleRepository
{
    Task<IReadOnlyCollection<Role>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Role?> GetByIdAsync(int roleId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Role>> GetByIdsAsync(IEnumerable<int> roleIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserRole>> GetUserRolesAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserRole?> GetUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken = default);
    Task AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken = default);
    void RemoveUserRole(UserRole userRole);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDatabaseHealthChecker
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
}
