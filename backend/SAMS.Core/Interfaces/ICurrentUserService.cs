namespace SAMS.Core.Interfaces;

public interface ICurrentUserService
{
    int? UserId { get; }
    string? Email { get; }
    int? DepartmentId { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string roleName);
}
