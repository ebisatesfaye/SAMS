using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed partial class DepartmentHeadRepository
{
    // ========================================================================
    // Students
    // ========================================================================
    public async Task<IReadOnlyCollection<StudentDto>> GetStudentsAsync(
        int departmentId,
        int? batchId,
        int? sectionId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Students.AsNoTracking().Where(s => s.Section.Batch.DepartmentId == departmentId);
        if (batchId.HasValue) query = query.Where(s => s.Section.BatchId == batchId.Value);
        if (sectionId.HasValue) query = query.Where(s => s.SectionId == sectionId.Value);
        if (isActive.HasValue) query = query.Where(s => s.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.StudentNumber.ToLower().Contains(term)
                || s.FirstName.ToLower().Contains(term)
                || s.LastName.ToLower().Contains(term));
        }

        return await query
            .OrderBy(s => s.StudentNumber)
            .Select(s => new StudentDto
            {
                StudentId = s.StudentId,
                StudentNumber = s.StudentNumber,
                FirstName = s.FirstName,
                MiddleName = s.MiddleName,
                LastName = s.LastName,
                SectionId = s.SectionId,
                SectionName = s.Section.SectionName,
                BatchId = s.Section.BatchId,
                BatchName = s.Section.Batch.BatchName,
                EnrollmentDate = s.EnrollmentDate,
                IsActive = s.IsActive
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Student?> GetStudentWithSectionAsync(int studentId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Students.AsQueryable() : _dbContext.Students.AsNoTracking())
            .Include(s => s.Section)
            .ThenInclude(sec => sec.Batch)
            .FirstOrDefaultAsync(s => s.StudentId == studentId, cancellationToken);

    public async Task<bool> StudentNumberExistsAsync(string studentNumber, int? excludeStudentId = null, CancellationToken cancellationToken = default)
    {
        var num = studentNumber.Trim().ToLower();
        var query = _dbContext.Students.AsNoTracking().Where(s => s.StudentNumber.ToLower() == num);
        if (excludeStudentId.HasValue) query = query.Where(s => s.StudentId != excludeStudentId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<string>> GetExistingStudentNumbersAsync(
        IEnumerable<string> studentNumbers,
        CancellationToken cancellationToken = default)
    {
        var normalized = studentNumbers.Select(n => n.Trim().ToUpper()).Distinct().ToArray();
        return await _dbContext.Students
            .AsNoTracking()
            .Where(s => normalized.Contains(s.StudentNumber.ToUpper()))
            .Select(s => s.StudentNumber)
            .ToArrayAsync(cancellationToken);
    }

    public async Task AddStudentAsync(Student student, CancellationToken cancellationToken = default) =>
        await _dbContext.Students.AddAsync(student, cancellationToken);

    public async Task AddStudentsRangeAsync(IEnumerable<Student> students, CancellationToken cancellationToken = default) =>
        await _dbContext.Students.AddRangeAsync(students, cancellationToken);

    // ========================================================================
    // Instructors
    // ========================================================================
    public async Task<IReadOnlyCollection<InstructorDto>> GetInstructorsAsync(
        int departmentId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Instructors.AsNoTracking().Where(i => i.DepartmentId == departmentId);
        if (isActive.HasValue) query = query.Where(i => i.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(i =>
                i.EmployeeNumber.ToLower().Contains(term)
                || i.User.FirstName.ToLower().Contains(term)
                || i.User.LastName.ToLower().Contains(term)
                || i.User.Email.ToLower().Contains(term));
        }

        return await query
            .OrderBy(i => i.User.FirstName)
            .ThenBy(i => i.User.LastName)
            .Select(i => new InstructorDto
            {
                InstructorId = i.InstructorId,
                UserId = i.UserId,
                EmployeeNumber = i.EmployeeNumber,
                FirstName = i.User.FirstName,
                MiddleName = i.User.MiddleName,
                LastName = i.User.LastName,
                Email = i.User.Email,
                PhoneNumber = i.User.PhoneNumber,
                DepartmentId = i.DepartmentId,
                HireDate = i.HireDate,
                IsActive = i.IsActive,
                AssignedOfferingCount = i.CourseOfferingInstructors.Count
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Instructor?> GetInstructorWithUserAsync(int instructorId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Instructors.AsQueryable() : _dbContext.Instructors.AsNoTracking())
            .Include(i => i.User)
            .FirstOrDefaultAsync(i => i.InstructorId == instructorId, cancellationToken);

    public async Task<bool> EmployeeNumberExistsAsync(string employeeNumber, int? excludeInstructorId = null, CancellationToken cancellationToken = default)
    {
        var num = employeeNumber.Trim().ToLower();
        var query = _dbContext.Instructors.AsNoTracking().Where(i => i.EmployeeNumber.ToLower() == num);
        if (excludeInstructorId.HasValue) query = query.Where(i => i.InstructorId != excludeInstructorId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddInstructorAsync(Instructor instructor, CancellationToken cancellationToken = default) =>
        await _dbContext.Instructors.AddAsync(instructor, cancellationToken);

    // ========================================================================
    // Courses & CourseOfferings
    // ========================================================================
    public async Task<IReadOnlyCollection<CourseDto>> GetCoursesAsync(
        int departmentId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Courses.AsNoTracking().Where(c => c.DepartmentId == departmentId);
        if (isActive.HasValue) query = query.Where(c => c.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c => c.CourseCode.ToLower().Contains(term) || c.CourseTitle.ToLower().Contains(term));
        }

        return await query
            .OrderBy(c => c.CourseCode)
            .Select(c => new CourseDto
            {
                CourseId = c.CourseId,
                DepartmentId = c.DepartmentId,
                CourseCode = c.CourseCode,
                CourseTitle = c.CourseTitle,
                CreditHours = c.CreditHours,
                IsActive = c.IsActive,
                OfferingCount = c.CourseOfferings.Count
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Course?> GetCourseByIdAsync(int courseId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Courses.AsQueryable() : _dbContext.Courses.AsNoTracking())
            .FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken);

    public async Task<bool> CourseCodeExistsAsync(int departmentId, string courseCode, int? excludeCourseId = null, CancellationToken cancellationToken = default)
    {
        var code = courseCode.Trim().ToLower();
        var query = _dbContext.Courses.AsNoTracking().Where(c => c.DepartmentId == departmentId && c.CourseCode.ToLower() == code);
        if (excludeCourseId.HasValue) query = query.Where(c => c.CourseId != excludeCourseId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddCourseAsync(Course course, CancellationToken cancellationToken = default) =>
        await _dbContext.Courses.AddAsync(course, cancellationToken);

    public async Task<IReadOnlyCollection<CourseOfferingDto>> GetCourseOfferingsAsync(
        int departmentId,
        int? semesterId,
        int? sectionId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CourseOfferings.AsNoTracking().Where(co => co.Course.DepartmentId == departmentId);
        if (semesterId.HasValue) query = query.Where(co => co.SemesterId == semesterId.Value);
        if (sectionId.HasValue) query = query.Where(co => co.SectionId == sectionId.Value);
        if (isActive.HasValue) query = query.Where(co => co.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(co =>
                co.OfferingCode.ToLower().Contains(term)
                || co.Course.CourseCode.ToLower().Contains(term)
                || co.Course.CourseTitle.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(co => co.CreatedAt)
            .Select(co => new CourseOfferingDto
            {
                CourseOfferingId = co.CourseOfferingId,
                CourseId = co.CourseId,
                CourseCode = co.Course.CourseCode,
                CourseTitle = co.Course.CourseTitle,
                SemesterId = co.SemesterId,
                SemesterName = co.Semester.SemesterName,
                SectionId = co.SectionId,
                SectionName = co.Section.SectionName,
                BatchName = co.Section.Batch.BatchName,
                OfferingCode = co.OfferingCode,
                IsActive = co.IsActive,
                CreatedAt = co.CreatedAt,
                EnrollmentCount = co.Enrollments.Count,
                Instructors = co.CourseOfferingInstructors
                    .OrderByDescending(ci => ci.IsPrimary)
                    .Select(ci => new OfferingInstructorDto
                    {
                        InstructorId = ci.InstructorId,
                        EmployeeNumber = ci.Instructor.EmployeeNumber,
                        FullName = ci.Instructor.User.FirstName + " " + ci.Instructor.User.LastName,
                        IsPrimary = ci.IsPrimary,
                        AssignedAt = ci.AssignedAt
                    })
                    .ToArray()
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<CourseOffering?> GetCourseOfferingWithDetailsAsync(int offeringId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.CourseOfferings.AsQueryable() : _dbContext.CourseOfferings.AsNoTracking())
            .Include(co => co.Course)
            .FirstOrDefaultAsync(co => co.CourseOfferingId == offeringId, cancellationToken);

    public async Task<bool> OfferingCodeExistsAsync(int semesterId, string offeringCode, int? excludeOfferingId = null, CancellationToken cancellationToken = default)
    {
        var code = offeringCode.Trim().ToLower();
        var query = _dbContext.CourseOfferings.AsNoTracking().Where(co => co.SemesterId == semesterId && co.OfferingCode.ToLower() == code);
        if (excludeOfferingId.HasValue) query = query.Where(co => co.CourseOfferingId != excludeOfferingId.Value);
        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddCourseOfferingAsync(CourseOffering offering, CancellationToken cancellationToken = default) =>
        await _dbContext.CourseOfferings.AddAsync(offering, cancellationToken);

    public async Task<CourseOfferingInstructor?> GetOfferingInstructorAsync(int offeringId, int instructorId, CancellationToken cancellationToken = default) =>
        await _dbContext.CourseOfferingInstructors
            .FirstOrDefaultAsync(ci => ci.CourseOfferingId == offeringId && ci.InstructorId == instructorId, cancellationToken);

    public async Task ClearPrimaryInstructorsAsync(int offeringId, CancellationToken cancellationToken = default)
    {
        var primaries = await _dbContext.CourseOfferingInstructors
            .Where(ci => ci.CourseOfferingId == offeringId && ci.IsPrimary)
            .ToListAsync(cancellationToken);
        foreach (var item in primaries)
        {
            item.IsPrimary = false;
        }
    }

    public async Task AddOfferingInstructorAsync(CourseOfferingInstructor assignment, CancellationToken cancellationToken = default) =>
        await _dbContext.CourseOfferingInstructors.AddAsync(assignment, cancellationToken);

    public void RemoveOfferingInstructor(CourseOfferingInstructor assignment) =>
        _dbContext.CourseOfferingInstructors.Remove(assignment);

    // ========================================================================
    // Enrollments
    // ========================================================================
    public async Task<IReadOnlyCollection<EnrollmentDto>> GetOfferingEnrollmentsAsync(int offeringId, CancellationToken cancellationToken = default) =>
        await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseOfferingId == offeringId)
            .OrderBy(e => e.Student.StudentNumber)
            .Select(e => new EnrollmentDto
            {
                EnrollmentId = e.EnrollmentId,
                CourseOfferingId = e.CourseOfferingId,
                StudentId = e.StudentId,
                StudentNumber = e.Student.StudentNumber,
                StudentFullName = e.Student.FirstName + " " + e.Student.LastName,
                SectionName = e.Student.Section.SectionName,
                EnrollmentDate = e.EnrollmentDate,
                EnrollmentStatus = e.EnrollmentStatus.ToString()
            })
            .ToArrayAsync(cancellationToken);

    public async Task<Enrollment?> GetEnrollmentByIdAsync(int enrollmentId, bool asTracking = false, CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.Enrollments.AsQueryable() : _dbContext.Enrollments.AsNoTracking())
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId, cancellationToken);

    public async Task<bool> EnrollmentExistsAsync(int offeringId, int studentId, CancellationToken cancellationToken = default) =>
        await _dbContext.Enrollments.AsNoTracking()
            .AnyAsync(e => e.CourseOfferingId == offeringId && e.StudentId == studentId, cancellationToken);

    public async Task<IReadOnlyCollection<int>> GetActiveSectionStudentIdsAsync(int sectionId, CancellationToken cancellationToken = default) =>
        await _dbContext.Students.AsNoTracking()
            .Where(s => s.SectionId == sectionId && s.IsActive)
            .Select(s => s.StudentId)
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<int>> GetEnrolledStudentIdsAsync(int offeringId, CancellationToken cancellationToken = default) =>
        await _dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseOfferingId == offeringId)
            .Select(e => e.StudentId)
            .ToArrayAsync(cancellationToken);

    public async Task AddEnrollmentAsync(Enrollment enrollment, CancellationToken cancellationToken = default) =>
        await _dbContext.Enrollments.AddAsync(enrollment, cancellationToken);

    public async Task AddEnrollmentsRangeAsync(IEnumerable<Enrollment> enrollments, CancellationToken cancellationToken = default) =>
        await _dbContext.Enrollments.AddRangeAsync(enrollments, cancellationToken);

    // ========================================================================
    // Attendance Monitoring
    // ========================================================================
    public async Task<DepartmentAttendanceSummaryDto> GetAttendanceSummaryAsync(
        int departmentId,
        int? semesterId,
        int? courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CourseOfferings
            .AsNoTracking()
            .Where(co => co.Course.DepartmentId == departmentId);

        if (semesterId.HasValue) query = query.Where(co => co.SemesterId == semesterId.Value);
        if (courseOfferingId.HasValue) query = query.Where(co => co.CourseOfferingId == courseOfferingId.Value);

        var rows = await query
            .OrderBy(co => co.Course.CourseCode)
            .ThenBy(co => co.OfferingCode)
            .Select(co => new
            {
                co.CourseOfferingId,
                co.OfferingCode,
                co.Course.CourseCode,
                co.Course.CourseTitle,
                SemesterName = co.Semester.SemesterName,
                SectionName = co.Section.SectionName,
                TotalSessions = co.ClassSchedules.SelectMany(cs => cs.AttendanceSessions).Count(),
                CompletedSessions = co.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .Count(s => s.SessionStatus == SessionStatus.Completed),
                PresentCount = co.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .SelectMany(s => s.AttendanceRecords)
                    .Count(r => r.AttendanceStatus == AttendanceStatus.Present),
                AbsentCount = co.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .SelectMany(s => s.AttendanceRecords)
                    .Count(r => r.AttendanceStatus == AttendanceStatus.Absent),
                LateCount = co.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .SelectMany(s => s.AttendanceRecords)
                    .Count(r => r.AttendanceStatus == AttendanceStatus.Late)
            })
            .ToArrayAsync(cancellationToken);

        var offerings = rows.Select(r =>
        {
            var totalRecords = r.PresentCount + r.AbsentCount + r.LateCount;
            var rate = totalRecords > 0
                ? Math.Round((decimal)(r.PresentCount + r.LateCount) * 100m / totalRecords, 1)
                : 0m;

            return new OfferingAttendanceSummaryDto
            {
                CourseOfferingId = r.CourseOfferingId,
                OfferingCode = r.OfferingCode,
                CourseCode = r.CourseCode,
                CourseTitle = r.CourseTitle,
                SemesterName = r.SemesterName,
                SectionName = r.SectionName,
                TotalSessions = r.TotalSessions,
                CompletedSessions = r.CompletedSessions,
                PresentCount = r.PresentCount,
                AbsentCount = r.AbsentCount,
                LateCount = r.LateCount,
                AttendanceRatePercent = rate
            };
        }).ToArray();

        var totalPresent = offerings.Sum(o => o.PresentCount);
        var totalAbsent = offerings.Sum(o => o.AbsentCount);
        var totalLate = offerings.Sum(o => o.LateCount);
        var grandTotal = totalPresent + totalAbsent + totalLate;

        return new DepartmentAttendanceSummaryDto
        {
            TotalSessions = offerings.Sum(o => o.TotalSessions),
            PresentCount = totalPresent,
            AbsentCount = totalAbsent,
            LateCount = totalLate,
            OverallAttendanceRatePercent = grandTotal > 0
                ? Math.Round((decimal)(totalPresent + totalLate) * 100m / grandTotal, 1)
                : 0m,
            Offerings = offerings
        };
    }

    public async Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(
        int departmentId,
        int? courseOfferingId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.ClassSchedule.CourseOffering.Course.DepartmentId == departmentId);

        if (courseOfferingId.HasValue) query = query.Where(s => s.ClassSchedule.CourseOfferingId == courseOfferingId.Value);
        if (fromDate.HasValue) query = query.Where(s => s.SessionDate >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(s => s.SessionDate <= toDate.Value);

        return await query
            .OrderByDescending(s => s.SessionDate)
            .ThenByDescending(s => s.StartTime)
            .Select(s => new AttendanceSessionSummaryDto
            {
                AttendanceSessionId = s.AttendanceSessionId,
                ScheduleId = s.ScheduleId,
                CourseOfferingId = s.ClassSchedule.CourseOfferingId,
                OfferingCode = s.ClassSchedule.CourseOffering.OfferingCode,
                CourseCode = s.ClassSchedule.CourseOffering.Course.CourseCode,
                CourseTitle = s.ClassSchedule.CourseOffering.Course.CourseTitle,
                SectionName = s.ClassSchedule.CourseOffering.Section.SectionName,
                InstructorName = s.Instructor.User.FirstName + " " + s.Instructor.User.LastName,
                SessionDate = s.SessionDate,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                SessionStatus = s.SessionStatus.ToString(),
                PresentCount = s.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Present),
                AbsentCount = s.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Absent),
                LateCount = s.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Late)
            })
            .ToArrayAsync(cancellationToken);
    }

    public async Task<DepartmentAttendanceSessionDetailDto?> GetAttendanceSessionDetailAsync(
        int departmentId,
        int sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.AttendanceSessionId == sessionId
                        && s.ClassSchedule.CourseOffering.Course.DepartmentId == departmentId)
            .Select(s => new AttendanceSessionSummaryDto
            {
                AttendanceSessionId = s.AttendanceSessionId,
                ScheduleId = s.ScheduleId,
                CourseOfferingId = s.ClassSchedule.CourseOfferingId,
                OfferingCode = s.ClassSchedule.CourseOffering.OfferingCode,
                CourseCode = s.ClassSchedule.CourseOffering.Course.CourseCode,
                CourseTitle = s.ClassSchedule.CourseOffering.Course.CourseTitle,
                SectionName = s.ClassSchedule.CourseOffering.Section.SectionName,
                InstructorName = s.Instructor.User.FirstName + " " + s.Instructor.User.LastName,
                SessionDate = s.SessionDate,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                SessionStatus = s.SessionStatus.ToString(),
                PresentCount = s.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Present),
                AbsentCount = s.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Absent),
                LateCount = s.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Late)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return null;
        }

        var records = await _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.AttendanceSessionId == sessionId)
            .OrderBy(r => r.Enrollment.Student.StudentNumber)
            .Select(r => new AttendanceRecordDetailDto
            {
                AttendanceRecordId = r.AttendanceRecordId,
                StudentNumber = r.Enrollment.Student.StudentNumber,
                StudentName = r.Enrollment.Student.FirstName + " " + r.Enrollment.Student.LastName,
                AttendanceStatus = r.AttendanceStatus.ToString(),
                Remarks = r.Remarks,
                MarkedAt = r.MarkedAt,
                Changes = r.AttendanceChanges
                    .OrderByDescending(c => c.ChangedAt)
                    .Select(c => new AttendanceChangeAuditDto
                    {
                        AttendanceChangeId = c.AttendanceChangeId,
                        ChangedByName = c.ChangedByUser.FirstName + " " + c.ChangedByUser.LastName,
                        PreviousStatus = c.PreviousStatus.ToString(),
                        NewStatus = c.NewStatus.ToString(),
                        ChangeReason = c.ChangeReason,
                        ChangedAt = c.ChangedAt
                    })
                    .ToArray()
            })
            .ToArrayAsync(cancellationToken);

        return new DepartmentAttendanceSessionDetailDto
        {
            Session = session,
            Records = records
        };
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.SaveChangesAsync(cancellationToken);
}

