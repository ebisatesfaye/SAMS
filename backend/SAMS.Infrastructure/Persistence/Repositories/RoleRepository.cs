using Microsoft.EntityFrameworkCore;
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
}

