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
    Task<UserDto> UpdateCurrentProfileAsync(
        int userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<IReadOnlyCollection<UserDto>> GetAllUsersAsync(
        int? departmentScopeId = null,
        string? search = null,
        int? roleId = null,
        bool? isActive = null,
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
    Task<IReadOnlyCollection<RoleSummaryDto>> GetRoleSummariesAsync(CancellationToken cancellationToken = default);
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
    Task<IReadOnlyCollection<User>> GetAllWithRolesAsync(
        int? departmentId = null,
        string? search = null,
        int? roleId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<int> CountActiveUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IRoleRepository
{
    Task<IReadOnlyCollection<Role>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<RoleSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default);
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

public interface ICollegeService
{
    Task<IReadOnlyCollection<CollegeDto>> GetCollegesAsync(
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<CollegeDto> GetCollegeByIdAsync(int collegeId, CancellationToken cancellationToken = default);
    Task<CollegeDto> CreateCollegeAsync(CreateCollegeRequestDto request, CancellationToken cancellationToken = default);
    Task<CollegeDto> UpdateCollegeAsync(int collegeId, UpdateCollegeRequestDto request, CancellationToken cancellationToken = default);
    Task<CollegeDto> SetCollegeActiveAsync(int collegeId, bool isActive, CancellationToken cancellationToken = default);
}

public interface IDepartmentService
{
    Task<IReadOnlyCollection<DepartmentDto>> GetDepartmentsAsync(
        int? collegeId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<DepartmentDto> GetDepartmentByIdAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequestDto request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> UpdateDepartmentAsync(int departmentId, UpdateDepartmentRequestDto request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> SetDepartmentActiveAsync(int departmentId, bool isActive, CancellationToken cancellationToken = default);
}

public interface IDepartmentHeadService
{
    Task<IReadOnlyCollection<DepartmentHeadAssignmentDto>> GetDepartmentHeadsAsync(CancellationToken cancellationToken = default);
    Task<DepartmentHeadAssignmentDto> AssignDepartmentHeadAsync(
        AssignDepartmentHeadRequestDto request,
        CancellationToken cancellationToken = default);
    Task<DepartmentHeadAssignmentDto> UnassignDepartmentHeadAsync(
        int userId,
        CancellationToken cancellationToken = default);
}

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public interface ICollegeRepository
{
    Task<IReadOnlyCollection<CollegeDto>> GetAllAsync(
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<College?> GetByIdAsync(int collegeId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<CollegeDto?> GetDtoByIdAsync(int collegeId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string collegeCode, int? excludeCollegeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(College college, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDepartmentRepository
{
    Task<IReadOnlyCollection<DepartmentDto>> GetAllAsync(
        int? collegeId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<Department?> GetByIdAsync(int departmentId, bool asTracking = false, CancellationToken cancellationToken = default);
    Task<DepartmentDto?> GetDtoByIdAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeInCollegeAsync(
        int collegeId,
        string departmentCode,
        int? excludeDepartmentId = null,
        CancellationToken cancellationToken = default);
    Task AddAsync(Department department, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAdminDashboardRepository
{
    Task<AdminDashboardDto> GetDashboardSnapshotAsync(DateTime checkedAtUtc, CancellationToken cancellationToken = default);
}
