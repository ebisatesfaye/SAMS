using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed partial class InstructorRepository
{
    public async Task<CourseOffering?> GetCourseOfferingAsync(int courseOfferingId, CancellationToken cancellationToken = default) =>
        await _dbContext.CourseOfferings
            .AsNoTracking()
            .FirstOrDefaultAsync(co => co.CourseOfferingId == courseOfferingId, cancellationToken);

    public async Task<IReadOnlyCollection<InstructorClassScheduleDto>> GetSchedulesAsync(
        int instructorId,
        int? courseOfferingId,
        byte? dayOfWeek,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ClassSchedules
            .AsNoTracking()
            .Where(cs => cs.CourseOffering.CourseOfferingInstructors.Any(coi => coi.InstructorId == instructorId));

        if (courseOfferingId.HasValue) query = query.Where(cs => cs.CourseOfferingId == courseOfferingId.Value);
        if (dayOfWeek.HasValue) query = query.Where(cs => cs.DayOfWeek == dayOfWeek.Value);
        if (isActive.HasValue) query = query.Where(cs => cs.IsActive == isActive.Value);

        var rows = await query
            .OrderByDescending(cs => cs.IsActive)
            .ThenBy(cs => cs.DayOfWeek)
            .ThenBy(cs => cs.StartTime)
            .Select(cs => new
            {
                cs.ScheduleId,
                cs.CourseOfferingId,
                cs.CourseOffering.OfferingCode,
                cs.CourseOffering.Course.CourseCode,
                cs.CourseOffering.Course.CourseTitle,
                BatchName = cs.CourseOffering.Section.Batch.BatchName,
                SectionName = cs.CourseOffering.Section.SectionName,
                cs.DayOfWeek,
                cs.StartTime,
                cs.EndTime,
                cs.Room,
                cs.EffectiveFrom,
                cs.EffectiveTo,
                cs.IsActive,
                SessionCount = cs.AttendanceSessions.Count
            })
            .ToArrayAsync(cancellationToken);

        return rows.Select(cs => new InstructorClassScheduleDto
        {
            ScheduleId = cs.ScheduleId,
            CourseOfferingId = cs.CourseOfferingId,
            OfferingCode = cs.OfferingCode,
            CourseCode = cs.CourseCode,
            CourseTitle = cs.CourseTitle,
            BatchName = cs.BatchName,
            SectionName = cs.SectionName,
            DayOfWeek = cs.DayOfWeek,
            DayName = GetDayName(cs.DayOfWeek),
            StartTime = cs.StartTime,
            EndTime = cs.EndTime,
            Room = cs.Room,
            EffectiveFrom = cs.EffectiveFrom,
            EffectiveTo = cs.EffectiveTo,
            IsActive = cs.IsActive,
            SessionCount = cs.SessionCount
        }).ToArray();
    }

    public async Task<ClassSchedule?> GetScheduleWithOfferingAsync(
        int scheduleId,
        bool asTracking = false,
        CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.ClassSchedules.AsQueryable() : _dbContext.ClassSchedules.AsNoTracking())
            .Include(cs => cs.CourseOffering)
            .FirstOrDefaultAsync(cs => cs.ScheduleId == scheduleId, cancellationToken);

    public async Task<string?> FindScheduleConflictAsync(
        int courseOfferingId,
        byte dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        string? room,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        int? excludeScheduleId = null,
        CancellationToken cancellationToken = default)
    {
        var targetInstructorIds = await _dbContext.CourseOfferingInstructors
            .AsNoTracking()
            .Where(coi => coi.CourseOfferingId == courseOfferingId)
            .Select(coi => coi.InstructorId)
            .ToArrayAsync(cancellationToken);

        var normalizedRoom = string.IsNullOrWhiteSpace(room) ? null : room.Trim().ToLowerInvariant();

        var candidatesQuery = _dbContext.ClassSchedules
            .AsNoTracking()
            .Where(cs => cs.IsActive
                         && cs.CourseOffering.IsActive
                         && cs.DayOfWeek == dayOfWeek
                         && cs.StartTime < endTime
                         && startTime < cs.EndTime);

        if (excludeScheduleId.HasValue)
        {
            candidatesQuery = candidatesQuery.Where(cs => cs.ScheduleId != excludeScheduleId.Value);
        }

        var candidates = await candidatesQuery
            .OrderBy(cs => cs.StartTime)
            .Select(cs => new
            {
                cs.ScheduleId,
                cs.CourseOfferingId,
                cs.CourseOffering.OfferingCode,
                cs.CourseOffering.Course.CourseCode,
                cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                cs.StartTime,
                cs.EndTime,
                cs.Room,
                cs.EffectiveFrom,
                cs.EffectiveTo,
                InstructorIds = cs.CourseOffering.CourseOfferingInstructors.Select(coi => coi.InstructorId)
            })
            .ToArrayAsync(cancellationToken);

        var newEnd = effectiveTo ?? DateOnly.MaxValue;
        var dayName = GetDayName(dayOfWeek);

        var overlappingByDate = candidates.Where(c =>
        {
            var existingEnd = c.EffectiveTo ?? DateOnly.MaxValue;
            return effectiveFrom <= existingEnd && c.EffectiveFrom <= newEnd;
        }).ToArray();

        static string FormatRange(TimeOnly start, TimeOnly end, DateOnly effFrom, DateOnly? effTo)
        {
            var effWindow = effTo.HasValue
                ? $"{effFrom:yyyy-MM-dd} to {effTo.Value:yyyy-MM-dd}"
                : $"{effFrom:yyyy-MM-dd} onward";
            return $"{start:HH\\:mm}–{end:HH\\:mm} ({effWindow})";
        }

        // 1. Same course offering overlap
        var sameOfferingConflict = overlappingByDate.FirstOrDefault(c => c.CourseOfferingId == courseOfferingId);
        if (sameOfferingConflict is not null)
        {
            return $"Schedule conflict: {sameOfferingConflict.CourseCode} ({sameOfferingConflict.SectionName}, {sameOfferingConflict.OfferingCode}) already has an active schedule on {dayName} from {FormatRange(sameOfferingConflict.StartTime, sameOfferingConflict.EndTime, sameOfferingConflict.EffectiveFrom, sameOfferingConflict.EffectiveTo)}.";
        }

        // 2. Instructor overlap across course offerings
        var instructorConflict = overlappingByDate.FirstOrDefault(c =>
            c.InstructorIds.Any(id => targetInstructorIds.Contains(id)));
        if (instructorConflict is not null)
        {
            return $"Instructor schedule conflict: You are already scheduled to teach {instructorConflict.CourseCode} ({instructorConflict.SectionName}) on {dayName} from {FormatRange(instructorConflict.StartTime, instructorConflict.EndTime, instructorConflict.EffectiveFrom, instructorConflict.EffectiveTo)}.";
        }

        // 3. Room overlap across any active offering
        if (!string.IsNullOrEmpty(normalizedRoom))
        {
            var roomConflict = overlappingByDate.FirstOrDefault(c =>
                !string.IsNullOrWhiteSpace(c.Room)
                && string.Equals(c.Room.Trim(), room!.Trim(), StringComparison.OrdinalIgnoreCase));
            if (roomConflict is not null)
            {
                return $"Room conflict: {room!.Trim()} is already reserved for {roomConflict.CourseCode} ({roomConflict.SectionName}) on {dayName} from {FormatRange(roomConflict.StartTime, roomConflict.EndTime, roomConflict.EffectiveFrom, roomConflict.EffectiveTo)}.";
            }
        }

        return null;
    }

    public async Task AddScheduleAsync(ClassSchedule schedule, CancellationToken cancellationToken = default) =>
        await _dbContext.ClassSchedules.AddAsync(schedule, cancellationToken);

    public async Task<bool> AttendanceSessionExistsAsync(int scheduleId, DateOnly sessionDate, CancellationToken cancellationToken = default) =>
        await _dbContext.AttendanceSessions
            .AsNoTracking()
            .AnyAsync(s => s.ScheduleId == scheduleId && s.SessionDate == sessionDate, cancellationToken);

    public async Task<IReadOnlyCollection<int>> GetEnrolledEnrollmentIdsAsync(
        int courseOfferingId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseOfferingId == courseOfferingId
                        && e.EnrollmentStatus == EnrollmentStatus.Enrolled
                        && e.Student.IsActive)
            .Select(e => e.EnrollmentId)
            .ToArrayAsync(cancellationToken);

    public async Task AddAttendanceSessionAsync(AttendanceSession session, CancellationToken cancellationToken = default) =>
        await _dbContext.AttendanceSessions.AddAsync(session, cancellationToken);

    public async Task AddAttendanceRecordsRangeAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default) =>
        await _dbContext.AttendanceRecords.AddRangeAsync(records, cancellationToken);

    public async Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(
        int instructorId,
        int? courseOfferingId,
        int? scheduleId,
        DateOnly? fromDate,
        DateOnly? toDate,
        SessionStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.ClassSchedule.CourseOffering.CourseOfferingInstructors
                .Any(coi => coi.InstructorId == instructorId));

        if (courseOfferingId.HasValue) query = query.Where(s => s.ClassSchedule.CourseOfferingId == courseOfferingId.Value);
        if (scheduleId.HasValue) query = query.Where(s => s.ScheduleId == scheduleId.Value);
        if (fromDate.HasValue) query = query.Where(s => s.SessionDate >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(s => s.SessionDate <= toDate.Value);
        if (status.HasValue) query = query.Where(s => s.SessionStatus == status.Value);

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

    public async Task<AttendanceSession?> GetAttendanceSessionWithRecordsAsync(
        int sessionId,
        bool asTracking = false,
        CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.AttendanceSessions.AsQueryable() : _dbContext.AttendanceSessions.AsNoTracking())
            .Include(s => s.ClassSchedule)
            .Include(s => s.AttendanceRecords)
            .FirstOrDefaultAsync(s => s.AttendanceSessionId == sessionId, cancellationToken);

    public async Task<InstructorAttendanceSessionDetailDto?> GetAttendanceSessionDetailAsync(
        int instructorId,
        int sessionId,
        CancellationToken cancellationToken = default)
    {
        var sessionMeta = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.AttendanceSessionId == sessionId
                        && s.ClassSchedule.CourseOffering.CourseOfferingInstructors
                            .Any(coi => coi.InstructorId == instructorId))
            .Select(s => new
            {
                s.ScheduleId,
                s.ClassSchedule.Room,
                Summary = new AttendanceSessionSummaryDto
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
                }
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (sessionMeta is null)
        {
            return null;
        }

        var records = await _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.AttendanceSessionId == sessionId)
            .OrderBy(r => r.Enrollment.Student.StudentNumber)
            .Select(r => new InstructorAttendanceRecordDto
            {
                AttendanceRecordId = r.AttendanceRecordId,
                EnrollmentId = r.EnrollmentId,
                StudentId = r.Enrollment.StudentId,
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

        return new InstructorAttendanceSessionDetailDto
        {
            Session = sessionMeta.Summary,
            ScheduleId = sessionMeta.ScheduleId,
            Room = sessionMeta.Room,
            Records = records
        };
    }

    public async Task<AttendanceRecord?> GetAttendanceRecordWithSessionAndOfferingAsync(
        int recordId,
        bool asTracking = false,
        CancellationToken cancellationToken = default) =>
        await (asTracking ? _dbContext.AttendanceRecords.AsQueryable() : _dbContext.AttendanceRecords.AsNoTracking())
            .Include(r => r.AttendanceSession)
            .ThenInclude(s => s.ClassSchedule)
            .FirstOrDefaultAsync(r => r.AttendanceRecordId == recordId, cancellationToken);

    public async Task AddAttendanceChangeAsync(AttendanceChange change, CancellationToken cancellationToken = default) =>
        await _dbContext.AttendanceChanges.AddAsync(change, cancellationToken);

    public async Task<InstructorAttendanceRecordDto?> GetAttendanceRecordDetailAsync(
        int recordId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.AttendanceRecordId == recordId)
            .Select(r => new InstructorAttendanceRecordDto
            {
                AttendanceRecordId = r.AttendanceRecordId,
                EnrollmentId = r.EnrollmentId,
                StudentId = r.Enrollment.StudentId,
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
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<InstructorAttendanceReportDto> GetAttendanceReportAsync(
        int instructorId,
        int? courseOfferingId,
        int? semesterId,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CourseOfferings
            .AsNoTracking()
            .Where(co => co.CourseOfferingInstructors.Any(coi => coi.InstructorId == instructorId));

        if (courseOfferingId.HasValue) query = query.Where(co => co.CourseOfferingId == courseOfferingId.Value);
        if (semesterId.HasValue) query = query.Where(co => co.SemesterId == semesterId.Value);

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

        var offeringIds = offerings.Select(o => o.CourseOfferingId).ToHashSet();
        var allStudents = await GetMyStudentsAsync(instructorId, courseOfferingId, null, cancellationToken);
        var studentBreakdown = allStudents
            .Where(s => offeringIds.Contains(s.CourseOfferingId))
            .ToArray();

        return new InstructorAttendanceReportDto
        {
            TotalCourses = offerings.Length,
            TotalSessions = offerings.Sum(o => o.TotalSessions),
            CompletedSessions = offerings.Sum(o => o.CompletedSessions),
            PresentCount = totalPresent,
            AbsentCount = totalAbsent,
            LateCount = totalLate,
            OverallAttendanceRatePercent = grandTotal > 0
                ? Math.Round((decimal)(totalPresent + totalLate) * 100m / grandTotal, 1)
                : 0m,
            Offerings = offerings,
            StudentBreakdown = studentBreakdown
        };
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.SaveChangesAsync(cancellationToken);
}

