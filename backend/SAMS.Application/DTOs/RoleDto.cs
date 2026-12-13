namespace SAMS.Application.DTOs;

public sealed class RoleDto
{
    public int RoleId { get; init; }
    public string RoleName { get; init; } = string.Empty;
}

public sealed class RoleSummaryDto
{
    public int RoleId { get; init; }
    public string RoleName { get; init; } = string.Empty;
    public int TotalUsers { get; init; }
    public int ActiveUsers { get; init; }
}

public sealed class UserRoleDto
{
    public int RoleId { get; init; }
    public string RoleName { get; init; } = string.Empty;
    public DateTime AssignedAt { get; init; }
}

public sealed class AssignRoleRequestDto
{
    public int RoleId { get; init; }
}
