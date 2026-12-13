using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed partial class DepartmentHeadRepository : IDepartmentHeadRepository
{
    private readonly SAMSDbContext _dbContext;

    public DepartmentHeadRepository(SAMSDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<AcademicYearDto>> GetAcademicYearsAsync(
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AcademicYears.AsNoTracking().AsQueryable();
        if (activeOnly) query = query.Where(a => a.IsActive);

        return await query
            .OrderByDescending(a => a.IsCurrent)
            .ThenByDescending(a => a.StartDate)
            .Select(a => new AcademicYearDto
            {
                AcademicYearId = a.AcademicYearId,
                YearName = a.YearName,
                StartDate = a.StartDate,
                EndDate = a.EndDate,
                IsCurrent = a.IsCurrent,
                IsActive = a.IsActive
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<bool> AcademicYearExistsByNameAsync(string yearName, CancellationToken cancellationToken = default) =>
        await _dbContext.AcademicYears.AsNoTracking()
            .AnyAsync(a => a.YearName.ToLower() == yearName.Trim().ToLower(), cancellationToken);

    public async Task<AcademicYear?> GetAcademicYearByIdAsync(int academicYearId, CancellationToken cancellationToken = default) =>
        await _dbContext.AcademicYears.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcademicYearId == academicYearId, cancellationToken);

    public async Task AddAcademicYearAsync(AcademicYear year, CancellationToken cancellationToken = default) =>
        await _dbContext.AcademicYears.AddAsync(year, cancellationToken);

    public async Task ClearCurrentAcademicYearsAsync(CancellationToken cancellationToken = default)
    {
        var currents = await _dbContext.AcademicYears.Where(a => a.IsCurrent).ToListAsync(cancellationToken);
        foreach (var item in currents)
        {
            item.IsCurrent = false;
        }
    }

    // ========================================================================
    // Dashboard
    // ========================================================================
    public async Task<DepartmentHeadDashboardDto> GetDashboardAsync(
        int departmentId,
        string headName,
        CancellationToken cancellationToken = default)
    {
        var department = await _dbContext.Departments
            .AsNoTracking()
            .Include(d => d.College)
            .FirstAsync(d => d.DepartmentId == departmentId, cancellationToken);

        var totalStudents = await _dbContext.Students
            .AsNoTracking()
            .CountAsync(s => s.Section.Batch.DepartmentId == departmentId, cancellationToken);

        var activeStudents = await _dbContext.Students
            .AsNoTracking()
            .CountAsync(s => s.IsActive && s.Section.Batch.DepartmentId == departmentId, cancellationToken);

        var totalCourses = await _dbContext.Courses
            .AsNoTracking()
            .CountAsync(c => c.DepartmentId == departmentId, cancellationToken);

        var activeClasses = await _dbContext.CourseOfferings
            .AsNoTracking()
            .CountAsync(co => co.IsActive && co.Course.DepartmentId == departmentId, cancellationToken);

        var activeSections = await _dbContext.Sections
            .AsNoTracking()
            .CountAsync(s => s.IsActive && s.Batch.DepartmentId == departmentId, cancellationToken);

        var totalInstructors = await _dbContext.Instructors
            .AsNoTracking()
            .CountAsync(i => i.DepartmentId == departmentId, cancellationToken);

        var attendanceStats = await _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(ar => ar.AttendanceSession.ClassSchedule.CourseOffering.Course.DepartmentId == departmentId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Attended = g.Count(r =>
                    r.AttendanceStatus == AttendanceStatus.Present
                    || r.AttendanceStatus == AttendanceStatus.Late)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var attendanceRate = attendanceStats is { Total: > 0 }
            ? Math.Round((decimal)attendanceStats.Attended * 100m / attendanceStats.Total, 1)
            : 0m;

        var recentBatches = await _dbContext.Batches
            .AsNoTracking()
            .Where(b => b.DepartmentId == departmentId)
            .OrderByDescending(b => b.CreatedAt)
            .Take(4)
            .Select(b => new RecentActivityDto
            {
                TimestampUtc = b.CreatedAt,
                Activity = "Batch created",
                ActorOrSubject = headName,
                Details = b.BatchName,
                Category = "batch"
            })
            .ToArrayAsync(cancellationToken);

        var recentOfferings = await _dbContext.CourseOfferings
            .AsNoTracking()
            .Where(co => co.Course.DepartmentId == departmentId)
            .OrderByDescending(co => co.CreatedAt)
            .Take(4)
            .Select(co => new RecentActivityDto
            {
                TimestampUtc = co.CreatedAt,
                Activity = "Course offering created",
                ActorOrSubject = headName,
                Details = $"{co.Course.CourseCode} — {co.Section.SectionName}",
                Category = "course"
            })
            .ToArrayAsync(cancellationToken);

        var recentEnrollments = await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseOffering.Course.DepartmentId == departmentId)
            .OrderByDescending(e => e.EnrollmentDate)
            .Take(4)
            .Select(e => new RecentActivityDto
            {
                TimestampUtc = e.EnrollmentDate,
                Activity = "Student enrolled",
                ActorOrSubject = $"{e.Student.FirstName} {e.Student.LastName}",
                Details = $"{e.CourseOffering.Course.CourseCode} — {e.CourseOffering.OfferingCode}",
                Category = "student"
            })
            .ToArrayAsync(cancellationToken);

        var recentSessions = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.ClassSchedule.CourseOffering.Course.DepartmentId == departmentId)
            .OrderByDescending(s => s.CreatedAt)
            .Take(4)
            .Select(s => new RecentActivityDto
            {
                TimestampUtc = s.CreatedAt,
                Activity = "Attendance session started",
                ActorOrSubject = $"{s.Instructor.User.FirstName} {s.Instructor.User.LastName}",
                Details = $"{s.ClassSchedule.CourseOffering.Course.CourseCode} — {s.SessionDate}",
                Category = "attendance"
            })
            .ToArrayAsync(cancellationToken);

        var recentActivities = recentBatches
            .Concat(recentOfferings)
            .Concat(recentEnrollments)
            .Concat(recentSessions)
            .OrderByDescending(a => a.TimestampUtc)
            .Take(10)
            .ToArray();

        var notifications = new List<SystemNotificationDto>();

        var offeringsMissingInstructor = await _dbContext.CourseOfferings
            .AsNoTracking()
            .CountAsync(co =>
                co.IsActive
                && co.Course.DepartmentId == departmentId
                && !co.CourseOfferingInstructors.Any(), cancellationToken);

        if (offeringsMissingInstructor > 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "offerings-missing-instructor",
                Severity = "warning",
                Title = "Offerings Without Instructor",
                Message = $"{offeringsMissingInstructor} active course offering(s) do not have an assigned instructor yet.",
                TargetRoute = "/dept/courses"
            });
        }

        var offeringsWithoutEnrollments = await _dbContext.CourseOfferings
            .AsNoTracking()
            .CountAsync(co =>
                co.IsActive
                && co.Course.DepartmentId == departmentId
                && !co.Enrollments.Any(), cancellationToken);

        if (offeringsWithoutEnrollments > 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "offerings-no-enrollments",
                Severity = "info",
                Title = "Offerings Pending Enrollment",
                Message = $"{offeringsWithoutEnrollments} active course offering(s) currently have 0 enrolled students.",
                TargetRoute = "/dept/courses"
            });
        }

        return new DepartmentHeadDashboardDto
        {
            TotalStudents = totalStudents,
            ActiveStudents = activeStudents,
            TotalCourses = totalCourses,
            ActiveClasses = activeClasses,
            TotalInstructors = totalInstructors,
            AttendanceRatePercent = attendanceRate,
            RecentActivities = recentActivities,
            Notifications = notifications,
            Department = new DepartmentInfoDto
            {
                DepartmentId = department.DepartmentId,
                DepartmentCode = department.DepartmentCode,
                DepartmentName = department.DepartmentName,
                CollegeName = department.College.CollegeName,
                DepartmentHeadName = headName,
                TotalStudents = totalStudents,
                TotalCourses = totalCourses,
                ActiveSections = activeSections
            }
        };
    }

    // ========================================================================
    // Batches
    // ========================================================================
    public async Task<IReadOnlyCollection<BatchDto>> GetBatchesAsync(
        int departmentId,
        int? academicYearId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Batches.AsNoTracking().Where(b => b.DepartmentId == departmentId);
        if (academicYearId.HasValue) query = query.Where(b => b.AcademicYearId == academicYearId.Value);
        if (isActive.HasValue) query = query.Where(b => b.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(b => b.BatchName.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BatchDto
            {
                BatchId = b.BatchId,
                DepartmentId = b.DepartmentId,
                AcademicYearId = b.AcademicYearId,
                AcademicYearName = b.AcademicYear.YearName,
                BatchName = b.BatchName,
                IsActive = b.IsActive,
                CreatedAt = b.CreatedAt,
                SectionCount = b.Sections.Count
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Batch?> GetBatchByIdAsync(int batchId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Batches.AsQueryable() : _dbContext.Batches.AsNoTracking())
            .FirstOrDefaultAsync(b => b.BatchId == batchId, cancellationToken);

    public async Task<bool> BatchExistsAsync(int departmentId, int academicYearId, string batchName, int? excludeBatchId = null, CancellationToken cancellationToken = default)
    {
        var name = batchName.Trim().ToLower();
        var query = _dbContext.Batches.AsNoTracking().Where(b =>
            b.DepartmentId == departmentId && b.AcademicYearId == academicYearId && b.BatchName.ToLower() == name);
        if (excludeBatchId.HasValue) query = query.Where(b => b.BatchId != excludeBatchId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddBatchAsync(Batch batch, CancellationToken cancellationToken = default) =>
        await _dbContext.Batches.AddAsync(batch, cancellationToken);

    // ========================================================================
    // Sections
    // ========================================================================
    public async Task<IReadOnlyCollection<SectionDto>> GetSectionsAsync(
        int departmentId,
        int? batchId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Sections.AsNoTracking().Where(s => s.Batch.DepartmentId == departmentId);
        if (batchId.HasValue) query = query.Where(s => s.BatchId == batchId.Value);
        if (isActive.HasValue) query = query.Where(s => s.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s => s.SectionName.ToLower().Contains(term) || s.Batch.BatchName.ToLower().Contains(term));
        }

        return await query
            .OrderBy(s => s.Batch.BatchName)
            .ThenBy(s => s.SectionName)
            .Select(s => new SectionDto
            {
                SectionId = s.SectionId,
                BatchId = s.BatchId,
                BatchName = s.Batch.BatchName,
                AcademicYearName = s.Batch.AcademicYear.YearName,
                SectionName = s.SectionName,
                IsActive = s.IsActive,
                StudentCount = s.Students.Count
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Section?> GetSectionWithBatchAsync(int sectionId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Sections.AsQueryable() : _dbContext.Sections.AsNoTracking())
            .Include(s => s.Batch)
            .FirstOrDefaultAsync(s => s.SectionId == sectionId, cancellationToken);

    public async Task<bool> SectionExistsAsync(int batchId, string sectionName, int? excludeSectionId = null, CancellationToken cancellationToken = default)
    {
        var name = sectionName.Trim().ToLower();
        var query = _dbContext.Sections.AsNoTracking().Where(s => s.BatchId == batchId && s.SectionName.ToLower() == name);
        if (excludeSectionId.HasValue) query = query.Where(s => s.SectionId != excludeSectionId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddSectionAsync(Section section, CancellationToken cancellationToken = default) =>
        await _dbContext.Sections.AddAsync(section, cancellationToken);

    // ========================================================================
    // Semesters
    // ========================================================================
    public async Task<IReadOnlyCollection<SemesterDto>> GetSemestersAsync(
        int departmentId,
        int? academicYearId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Semesters.AsNoTracking().Where(s => s.DepartmentId == departmentId);
        if (academicYearId.HasValue) query = query.Where(s => s.AcademicYearId == academicYearId.Value);
        if (isActive.HasValue) query = query.Where(s => s.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s => s.SemesterName.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(s => s.StartDate)
            .Select(s => new SemesterDto
            {
                SemesterId = s.SemesterId,
                AcademicYearId = s.AcademicYearId,
                AcademicYearName = s.AcademicYear.YearName,
                DepartmentId = s.DepartmentId,
                SemesterName = s.SemesterName,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                IsActive = s.IsActive
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Semester?> GetSemesterByIdAsync(int semesterId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Semesters.AsQueryable() : _dbContext.Semesters.AsNoTracking())
            .FirstOrDefaultAsync(s => s.SemesterId == semesterId, cancellationToken);

    public async Task<bool> SemesterExistsAsync(int academicYearId, int departmentId, string semesterName, int? excludeSemesterId = null, CancellationToken cancellationToken = default)
    {
        var name = semesterName.Trim().ToLower();
        var query = _dbContext.Semesters.AsNoTracking().Where(s =>
            s.AcademicYearId == academicYearId && s.DepartmentId == departmentId && s.SemesterName.ToLower() == name);
        if (excludeSemesterId.HasValue) query = query.Where(s => s.SemesterId != excludeSemesterId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddSemesterAsync(Semester semester, CancellationToken cancellationToken = default) =>
        await _dbContext.Semesters.AddAsync(semester, cancellationToken);
}

