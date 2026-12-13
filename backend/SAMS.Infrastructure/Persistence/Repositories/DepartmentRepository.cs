using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly SAMSDbContext _dbContext;

    public DepartmentRepository(SAMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<DepartmentDto>> GetAllAsync(
        int? collegeId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.College)
            .Include(d => d.Users)
            .ThenInclude(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .AsQueryable();

        if (collegeId.HasValue)
        {
            query = query.Where(d => d.CollegeId == collegeId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(d => d.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(d =>
                d.DepartmentCode.ToLower().Contains(term)
                || d.DepartmentName.ToLower().Contains(term)
                || d.College.CollegeName.ToLower().Contains(term));
        }

        var departments = await query
            .OrderBy(d => d.College.CollegeName)
            .ThenBy(d => d.DepartmentName)
            .ToArrayAsync(cancellationToken);

        return departments.Select(MapToDto).ToArray();
    }

    public async Task<Department?> GetByIdAsync(
        int departmentId,
        bool asTracking = false,
        CancellationToken cancellationToken = default)
    {
        var query = asTracking
            ? _dbContext.Departments.AsQueryable()
            : _dbContext.Departments.AsNoTracking();

        return await query.FirstOrDefaultAsync(d => d.DepartmentId == departmentId, cancellationToken);
    }

    public async Task<DepartmentDto?> GetDtoByIdAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        var department = await _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.College)
            .Include(d => d.Users)
            .ThenInclude(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(d => d.DepartmentId == departmentId, cancellationToken);

        return department is null ? null : MapToDto(department);
    }

    public async Task<bool> ExistsByCodeInCollegeAsync(
        int collegeId,
        string departmentCode,
        int? excludeDepartmentId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = departmentCode.Trim().ToLower();
        var query = _dbContext.Departments
            .AsNoTracking()
            .Where(d => d.CollegeId == collegeId && d.DepartmentCode.ToLower() == normalized);

        if (excludeDepartmentId.HasValue)
        {
            query = query.Where(d => d.DepartmentId != excludeDepartmentId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddAsync(Department department, CancellationToken cancellationToken = default)
    {
        await _dbContext.Departments.AddAsync(department, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static DepartmentDto MapToDto(Department d)
    {
        var activeHead = d.Users.FirstOrDefault(u =>
            u.IsActive && u.UserRoles.Any(ur =>
                string.Equals(ur.Role.RoleName, SystemRole.DepartmentHead, StringComparison.OrdinalIgnoreCase)));

        return new DepartmentDto
        {
            DepartmentId = d.DepartmentId,
            CollegeId = d.CollegeId,
            CollegeCode = d.College.CollegeCode,
            CollegeName = d.College.CollegeName,
            DepartmentCode = d.DepartmentCode,
            DepartmentName = d.DepartmentName,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt,
            UserCount = d.Users.Count,
            AssignedHeadUserId = activeHead?.UserId,
            AssignedHeadName = activeHead is null
                ? null
                : string.Join(" ", new[] { activeHead.FirstName, activeHead.MiddleName, activeHead.LastName }
                    .Where(s => !string.IsNullOrWhiteSpace(s)))
        };
    }
}

