using SAMS.Application.Exceptions;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.API.Extensions;

public static class CurrentUserExtensions
{
    public static int GetRequiredUserId(this ICurrentUserService currentUserService)
    {
        if (!currentUserService.UserId.HasValue)
        {
            throw new AppException("Authentication is required.", StatusCodes.Status401Unauthorized);
        }

        return currentUserService.UserId.Value;
    }

    public static int? ResolveDepartmentScopeId(this ICurrentUserService currentUserService)
    {
        if (currentUserService.IsInRole(SystemRole.SystemAdministrator))
        {
            return null;
        }

        if (!currentUserService.DepartmentId.HasValue)
        {
            throw new AppException(
                "Department scope is required for non-administrator access.",
                StatusCodes.Status403Forbidden);
        }

        return currentUserService.DepartmentId.Value;
    }
}

