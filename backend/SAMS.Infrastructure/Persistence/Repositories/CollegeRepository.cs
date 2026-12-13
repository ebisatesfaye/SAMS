using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed class CollegeRepository : ICollegeRepository
{
    private readonly SAMSDbContext _dbContext;

    public CollegeRepository(SAMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<CollegeDto>> GetAllAsync(
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Colleges.AsNoTracking().AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(c => c.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.CollegeCode.ToLower().Contains(term)
                || c.CollegeName.ToLower().Contains(term));
        }

        return await query
            .OrderBy(c => c.CollegeName)
            .Select(c => new CollegeDto
            {
                CollegeId = c.CollegeId,
                CollegeCode = c.CollegeCode,
                CollegeName = c.CollegeName,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                DepartmentCount = c.Departments.Count
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<College?> GetByIdAsync(
        int collegeId,
        bool asTracking = false,
        CancellationToken cancellationToken = default)
    {
        var query = asTracking
            ? _dbContext.Colleges.AsQueryable()
            : _dbContext.Colleges.AsNoTracking();

        return await query.FirstOrDefaultAsync(c => c.CollegeId == collegeId, cancellationToken);
    }

    public async Task<CollegeDto?> GetDtoByIdAsync(int collegeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Colleges
            .AsNoTracking()
            .Where(c => c.CollegeId == collegeId)
            .Select(c => new CollegeDto
            {
                CollegeId = c.CollegeId,
                CollegeCode = c.CollegeCode,
                CollegeName = c.CollegeName,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                DepartmentCount = c.Departments.Count
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string collegeCode,
        int? excludeCollegeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = collegeCode.Trim().ToLower();
        var query = _dbContext.Colleges
            .AsNoTracking()
            .Where(c => c.CollegeCode.ToLower() == normalized);

        if (excludeCollegeId.HasValue)
        {
            query = query.Where(c => c.CollegeId != excludeCollegeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddAsync(College college, CancellationToken cancellationToken = default)
    {
        await _dbContext.Colleges.AddAsync(college, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

