using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class AdminDashboardService : IAdminDashboardService
{
    private readonly IAdminDashboardRepository _dashboardRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AdminDashboardService(
        IAdminDashboardRepository dashboardRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _dashboardRepository = dashboardRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        return await _dashboardRepository.GetDashboardSnapshotAsync(_dateTimeProvider.UtcNow, cancellationToken);
    }
}

