using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class HealthService : IHealthService
{
    private readonly IDatabaseHealthChecker _databaseHealthChecker;
    private readonly IDateTimeProvider _dateTimeProvider;

    public HealthService(IDatabaseHealthChecker databaseHealthChecker, IDateTimeProvider dateTimeProvider)
    {
        _databaseHealthChecker = databaseHealthChecker;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<HealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var canConnect = false;
        try
        {
            canConnect = await _databaseHealthChecker.CanConnectAsync(cancellationToken);
        }
        catch
        {
            canConnect = false;
        }

        return new HealthStatusDto
        {
            ApiService = "SAMS.API",
            Status = canConnect ? "Healthy" : "Degraded",
            OrmProvider = "Entity Framework Core (Microting MySQL)",
            DatabaseStatus = canConnect ? "Connected" : "Unavailable",
            CheckedAtUtc = _dateTimeProvider.UtcNow
        };
    }
}
