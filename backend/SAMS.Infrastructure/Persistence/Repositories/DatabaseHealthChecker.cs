using SAMS.Application.Interfaces;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed class DatabaseHealthChecker : IDatabaseHealthChecker
{
    private readonly SAMSDbContext _dbContext;

    public DatabaseHealthChecker(SAMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database.CanConnectAsync(cancellationToken);
    }
}

