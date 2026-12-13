using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed class AdminDashboardRepository : IAdminDashboardRepository
{
    private readonly SAMSDbContext _dbContext;

    public AdminDashboardRepository(SAMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AdminDashboardDto> GetDashboardSnapshotAsync(
        DateTime checkedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var totalStudents = await _dbContext.Students.AsNoTracking().CountAsync(cancellationToken);
        var totalColleges = await _dbContext.Colleges.AsNoTracking().CountAsync(cancellationToken);
        var activeColleges = await _dbContext.Colleges.AsNoTracking().CountAsync(c => c.IsActive, cancellationToken);
        var totalDepartments = await _dbContext.Departments.AsNoTracking().CountAsync(cancellationToken);
        var activeDepartments = await _dbContext.Departments.AsNoTracking().CountAsync(d => d.IsActive, cancellationToken);
        var totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(cancellationToken);
        var activeUsers = await _dbContext.Users.AsNoTracking().CountAsync(u => u.IsActive, cancellationToken);
        var totalCourses = await _dbContext.Courses.AsNoTracking().CountAsync(cancellationToken);

        var recentColleges = await _dbContext.Colleges
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .Select(c => new RecentActivityDto
            {
                TimestampUtc = c.CreatedAt,
                Activity = "College registered",
                ActorOrSubject = c.CollegeCode,
                Details = c.CollegeName,
                Category = "college"
            })
            .ToArrayAsync(cancellationToken);

        var recentDepartments = await _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.College)
            .OrderByDescending(d => d.CreatedAt)
            .Take(5)
            .Select(d => new RecentActivityDto
            {
                TimestampUtc = d.CreatedAt,
                Activity = "Department added",
                ActorOrSubject = d.College.CollegeCode,
                Details = $"{d.DepartmentName} ({d.DepartmentCode})",
                Category = "department"
            })
            .ToArrayAsync(cancellationToken);

        var recentUserCreations = await _dbContext.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .Take(5)
            .Select(u => new RecentActivityDto
            {
                TimestampUtc = u.CreatedAt,
                Activity = "User registered",
                ActorOrSubject = $"{u.FirstName} {u.LastName}",
                Details = u.Email,
                Category = "user"
            })
            .ToArrayAsync(cancellationToken);

        var recentUserUpdates = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.UpdatedAt != null)
            .OrderByDescending(u => u.UpdatedAt)
            .Take(5)
            .Select(u => new RecentActivityDto
            {
                TimestampUtc = u.UpdatedAt!.Value,
                Activity = u.IsActive ? "User account updated" : "User account deactivated",
                ActorOrSubject = $"{u.FirstName} {u.LastName}",
                Details = u.Email,
                Category = "settings"
            })
            .ToArrayAsync(cancellationToken);

        var recentRoleAssignments = await _dbContext.UserRoles
            .AsNoTracking()
            .Include(ur => ur.User)
            .Include(ur => ur.Role)
            .OrderByDescending(ur => ur.AssignedAt)
            .Take(5)
            .Select(ur => new RecentActivityDto
            {
                TimestampUtc = ur.AssignedAt,
                Activity = "User role assigned",
                ActorOrSubject = $"{ur.User.FirstName} {ur.User.LastName}",
                Details = $"Role: {ur.Role.RoleName}",
                Category = "role"
            })
            .ToArrayAsync(cancellationToken);

        var recentActivities = recentColleges
            .Concat(recentDepartments)
            .Concat(recentUserCreations)
            .Concat(recentUserUpdates)
            .Concat(recentRoleAssignments)
            .OrderByDescending(a => a.TimestampUtc)
            .Take(10)
            .ToArray();

        // Build real operational notifications directly from current database state
        var notifications = new List<SystemNotificationDto>();

        var activeDeptsWithoutHead = await _dbContext.Departments
            .AsNoTracking()
            .Where(d => d.IsActive && !d.Users.Any(u =>
                u.IsActive && u.UserRoles.Any(ur => ur.Role.RoleName == SystemRole.DepartmentHead)))
            .Select(d => new { d.DepartmentId, d.DepartmentName, d.DepartmentCode })
            .ToArrayAsync(cancellationToken);

        if (activeDeptsWithoutHead.Length > 0)
        {
            var sample = string.Join(", ", activeDeptsWithoutHead.Take(3).Select(d => d.DepartmentCode));
            notifications.Add(new SystemNotificationDto
            {
                Id = "missing-dept-heads",
                Severity = "warning",
                Title = "Departments Awaiting Department Head",
                Message = $"{activeDeptsWithoutHead.Length} active department(s) do not have an assigned active Department Head ({sample}).",
                TargetRoute = "/department-heads"
            });
        }

        var emptyColleges = await _dbContext.Colleges
            .AsNoTracking()
            .Where(c => c.IsActive && !c.Departments.Any())
            .CountAsync(cancellationToken);

        if (emptyColleges > 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "empty-colleges",
                Severity = "info",
                Title = "Colleges Without Departments",
                Message = $"{emptyColleges} active college(s) do not have any registered departments yet.",
                TargetRoute = "/departments"
            });
        }

        var inactiveUsersCount = totalUsers - activeUsers;
        if (inactiveUsersCount > 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "inactive-users",
                Severity = "info",
                Title = "Inactive User Accounts",
                Message = $"{inactiveUsersCount} user account(s) are currently deactivated.",
                TargetRoute = "/users"
            });
        }

        var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);

        return new AdminDashboardDto
        {
            TotalStudents = totalStudents,
            TotalColleges = totalColleges,
            ActiveColleges = activeColleges,
            TotalDepartments = totalDepartments,
            ActiveDepartments = activeDepartments,
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            TotalCourses = totalCourses,
            RecentActivities = recentActivities,
            Notifications = notifications,
            Institution = new InstitutionInfoDto
            {
                InstitutionName = "Haramaya University",
                SystemName = "SAMS",
                Version = "v1.0.0",
                DatabaseStatus = canConnect ? "Connected" : "Unavailable",
                CheckedAtUtc = checkedAtUtc
            }
        };
    }
}

