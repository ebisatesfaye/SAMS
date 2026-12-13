using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly SAMSDbContext _dbContext;

    public RoleRepository(SAMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Role>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.RoleId)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<RoleSummaryDto>> GetSummariesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.RoleId)
            .Select(r => new RoleSummaryDto
            {
                RoleId = r.RoleId,
                RoleName = r.RoleName,
                TotalUsers = r.UserRoles.Count,
                ActiveUsers = r.UserRoles.Count(ur => ur.User.IsActive)
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Role?> GetByIdAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RoleId == roleId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Role>> GetByIdsAsync(
        IEnumerable<int> roleIds,
        CancellationToken cancellationToken = default)
    {
        var ids = roleIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return Array.Empty<Role>();
        }

        return await _dbContext.Roles
            .AsNoTracking()
            .Where(r => ids.Contains(r.RoleId))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<UserRole>> GetUserRolesAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserRoles
            .AsNoTracking()
            .Include(ur => ur.Role)
            .Where(ur => ur.UserId == userId)
            .OrderBy(ur => ur.RoleId)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<UserRole?> GetUserRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId, cancellationToken);
    }

    public async Task AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        await _dbContext.UserRoles.AddAsync(userRole, cancellationToken);
    }

    public void RemoveUserRole(UserRole userRole)
    {
        _dbContext.UserRoles.Remove(userRole);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
