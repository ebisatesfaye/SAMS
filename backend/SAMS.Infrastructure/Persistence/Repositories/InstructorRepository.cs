using Microsoft.EntityFrameworkCore;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.Infrastructure.Persistence.Repositories;

public sealed partial class InstructorRepository : IInstructorRepository
{
    private readonly SAMSDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public InstructorRepository(SAMSDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    private static string GetDayName(byte dayOfWeek) => dayOfWeek switch
    {
        1 => "Monday",
        2 => "Tuesday",
        3 => "Wednesday",
        4 => "Thursday",
        5 => "Friday",
        6 => "Saturday",
        7 => "Sunday",
        _ => "Unknown"
    };

    private static byte ToIsoDayOfWeek(System.DayOfWeek dow) => dow switch
    {
        System.DayOfWeek.Monday => 1,
        System.DayOfWeek.Tuesday => 2,
        System.DayOfWeek.Wednesday => 3,
        System.DayOfWeek.Thursday => 4,
        System.DayOfWeek.Friday => 5,
        System.DayOfWeek.Saturday => 6,
        System.DayOfWeek.Sunday => 7,
        _ => 1
    };

    public async Task<Instructor?> GetInstructorByUserIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await _dbContext.Instructors
            .AsNoTracking()
            .Include(i => i.User)
            .Include(i => i.Department)
            .FirstOrDefaultAsync(i => i.UserId == userId, cancellationToken);

    public async Task<bool> IsInstructorAssignedToOfferingAsync(
        int instructorId,
        int courseOfferingId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.CourseOfferingInstructors
            .AsNoTracking()
            .AnyAsync(coi => coi.InstructorId == instructorId && coi.CourseOfferingId == courseOfferingId, cancellationToken);

    public async Task<InstructorDashboardDto> GetDashboardAsync(Instructor instructor, CancellationToken cancellationToken = default)
    {
        var instructorId = instructor.InstructorId;

        var assignedOfferingIds = await _dbContext.CourseOfferingInstructors
            .AsNoTracking()
            .Where(coi => coi.InstructorId == instructorId && coi.CourseOffering.IsActive)
            .Select(coi => coi.CourseOfferingId)
            .ToArrayAsync(cancellationToken);

        var distinctStudentsCount = await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => assignedOfferingIds.Contains(e.CourseOfferingId)
                        && e.EnrollmentStatus == EnrollmentStatus.Enrolled)
            .Select(e => e.StudentId)
            .Distinct()
            .CountAsync(cancellationToken);

        var statusCounts = await _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.AttendanceSession.ClassSchedule.CourseOffering.CourseOfferingInstructors
                .Any(coi => coi.InstructorId == instructorId))
            .GroupBy(r => r.AttendanceStatus)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToArrayAsync(cancellationToken);

        var present = statusCounts.Where(x => x.Status == AttendanceStatus.Present).Sum(x => x.Count);
        var late = statusCounts.Where(x => x.Status == AttendanceStatus.Late).Sum(x => x.Count);
        var absent = statusCounts.Where(x => x.Status == AttendanceStatus.Absent).Sum(x => x.Count);
        var totalRecords = present + late + absent;
        var attendanceRate = totalRecords > 0 ? Math.Round((decimal)(present + late) * 100m / totalRecords, 1) : 0m;

        var openSessionsCount = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .CountAsync(s => s.SessionStatus == SessionStatus.Open
                             && s.ClassSchedule.CourseOffering.CourseOfferingInstructors
                                 .Any(coi => coi.InstructorId == instructorId), cancellationToken);

        var activeSchedules = await _dbContext.ClassSchedules
            .AsNoTracking()
            .Where(cs => cs.IsActive
                         && cs.CourseOffering.IsActive
                         && cs.CourseOffering.CourseOfferingInstructors.Any(coi => coi.InstructorId == instructorId))
            .Select(cs => new
            {
                cs.ScheduleId,
                cs.CourseOfferingId,
                cs.CourseOffering.Course.CourseCode,
                cs.CourseOffering.Course.CourseTitle,
                SectionName = cs.CourseOffering.Section.SectionName,
                cs.CourseOffering.OfferingCode,
                cs.DayOfWeek,
                cs.StartTime,
                cs.EndTime,
                cs.Room,
                cs.EffectiveFrom,
                cs.EffectiveTo,
                SemesterStart = cs.CourseOffering.Semester.StartDate,
                SemesterEnd = cs.CourseOffering.Semester.EndDate
            })
            .ToArrayAsync(cancellationToken);

        var today = DateOnly.FromDateTime(_dateTimeProvider.UtcNow);
        var horizonEnd = today.AddDays(14);

        var candidateScheduleDates = activeSchedules
            .Select(sch =>
            {
                var effectiveStart = sch.EffectiveFrom > sch.SemesterStart ? sch.EffectiveFrom : sch.SemesterStart;
                var effectiveEnd = sch.EffectiveTo.HasValue && sch.EffectiveTo.Value < sch.SemesterEnd
                    ? sch.EffectiveTo.Value
                    : sch.SemesterEnd;

                var windowStart = today > effectiveStart ? today : effectiveStart;
                var windowEnd = horizonEnd < effectiveEnd ? horizonEnd : effectiveEnd;

                DateOnly? nextDate = null;
                for (var d = windowStart; d <= windowEnd; d = d.AddDays(1))
                {
                    if (ToIsoDayOfWeek(d.DayOfWeek) == sch.DayOfWeek)
                    {
                        nextDate = d;
                        break;
                    }
                }

                return new { NextDate = nextDate, Schedule = sch };
            })
            .Where(x => x.NextDate.HasValue)
            .ToArray();

        var existingSessionsLookup = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.SessionDate >= today
                        && s.SessionDate <= horizonEnd
                        && s.ClassSchedule.CourseOffering.CourseOfferingInstructors
                            .Any(coi => coi.InstructorId == instructorId))
            .Select(s => new { s.AttendanceSessionId, s.ScheduleId, s.SessionDate, s.SessionStatus })
            .ToArrayAsync(cancellationToken);

        var sessionMap = existingSessionsLookup
            .GroupBy(x => (x.ScheduleId, x.SessionDate))
            .ToDictionary(g => g.Key, g => g.First());

        var upcomingClasses = candidateScheduleDates
            .OrderBy(x => x.NextDate!.Value)
            .ThenBy(x => x.Schedule.StartTime)
            .Take(8)
            .Select(x =>
            {
                sessionMap.TryGetValue((x.Schedule.ScheduleId, x.NextDate!.Value), out var matchedSession);
                return new UpcomingClassDto
                {
                    ScheduleId = x.Schedule.ScheduleId,
                    CourseOfferingId = x.Schedule.CourseOfferingId,
                    CourseCode = x.Schedule.CourseCode,
                    CourseTitle = x.Schedule.CourseTitle,
                    SectionName = x.Schedule.SectionName,
                    OfferingCode = x.Schedule.OfferingCode,
                    NextDate = x.NextDate!.Value,
                    DayName = GetDayName(x.Schedule.DayOfWeek),
                    StartTime = x.Schedule.StartTime,
                    EndTime = x.Schedule.EndTime,
                    Room = x.Schedule.Room,
                    HasSessionOnNextDate = matchedSession is not null,
                    ExistingSessionId = matchedSession?.AttendanceSessionId,
                    ExistingSessionStatus = matchedSession?.SessionStatus.ToString()
                };
            })
            .ToArray();

        // Recent real activities scoped to this instructor's offerings
        var recentSessions = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.ClassSchedule.CourseOffering.CourseOfferingInstructors.Any(coi => coi.InstructorId == instructorId))
            .OrderByDescending(s => s.CreatedAt)
            .Take(4)
            .Select(s => new RecentActivityDto
            {
                TimestampUtc = s.CompletedAt ?? s.CreatedAt,
                Activity = s.SessionStatus == SessionStatus.Completed ? "Attendance completed" : "Attendance session opened",
                ActorOrSubject = s.ClassSchedule.CourseOffering.Course.CourseCode + " - " + s.ClassSchedule.CourseOffering.Section.SectionName,
                Details = s.SessionDate.ToString("yyyy-MM-dd") + " (" + s.AttendanceRecords.Count + " students)"
            })
            .ToArrayAsync(cancellationToken);

        var recentCorrections = await _dbContext.AttendanceChanges
            .AsNoTracking()
            .Where(c => c.AttendanceRecord.AttendanceSession.ClassSchedule.CourseOffering.CourseOfferingInstructors
                .Any(coi => coi.InstructorId == instructorId))
            .OrderByDescending(c => c.ChangedAt)
            .Take(3)
            .Select(c => new RecentActivityDto
            {
                TimestampUtc = c.ChangedAt,
                Activity = "Attendance corrected",
                ActorOrSubject = c.AttendanceRecord.Enrollment.Student.StudentNumber,
                Details = c.PreviousStatus + " -> " + c.NewStatus + " (" + c.AttendanceRecord.AttendanceSession.ClassSchedule.CourseOffering.Course.CourseCode + ")"
            })
            .ToArrayAsync(cancellationToken);

        var recentAssignments = await _dbContext.CourseOfferingInstructors
            .AsNoTracking()
            .Where(coi => coi.InstructorId == instructorId)
            .OrderByDescending(coi => coi.AssignedAt)
            .Take(2)
            .Select(coi => new RecentActivityDto
            {
                TimestampUtc = coi.AssignedAt,
                Activity = "Course assigned",
                ActorOrSubject = coi.CourseOffering.Course.CourseCode,
                Details = coi.CourseOffering.OfferingCode + " • Section " + coi.CourseOffering.Section.SectionName
            })
            .ToArrayAsync(cancellationToken);

        var recentActivities = recentSessions
            .Concat(recentCorrections)
            .Concat(recentAssignments)
            .OrderByDescending(a => a.TimestampUtc)
            .Take(6)
            .ToArray();

        var notifications = new List<SystemNotificationDto>();
        if (openSessionsCount > 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "open-sessions",
                Severity = "warning",
                Title = "Open Attendance Sessions",
                Message = $"{openSessionsCount} attendance session(s) are still open and awaiting completion.",
                TargetRoute = "/instructor/attendance"
            });
        }

        if (assignedOfferingIds.Length > 0 && activeSchedules.Length == 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "missing-schedules",
                Severity = "info",
                Title = "Schedules Needed",
                Message = "Create class schedules for your assigned courses before starting attendance.",
                TargetRoute = "/instructor/classes"
            });
        }

        if (upcomingClasses.Length > 0)
        {
            var next = upcomingClasses[0];
            notifications.Add(new SystemNotificationDto
            {
                Id = "next-class",
                Severity = "info",
                Title = $"Upcoming: {next.CourseCode} ({next.NextDate:MMM dd})",
                Message = $"{next.StartTime:HH\\:mm} - {next.EndTime:HH\\:mm} {(string.IsNullOrWhiteSpace(next.Room) ? string.Empty : "in " + next.Room)}",
                TargetRoute = next.ExistingSessionId.HasValue
                    ? $"/instructor/attendance?sessionId={next.ExistingSessionId.Value}"
                    : $"/instructor/attendance?scheduleId={next.ScheduleId}&date={next.NextDate:yyyy-MM-dd}"
            });
        }

        var studentAttendanceCounts = await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => assignedOfferingIds.Contains(e.CourseOfferingId)
                        && e.EnrollmentStatus == EnrollmentStatus.Enrolled
                        && e.AttendanceRecords.Any())
            .Select(e => new
            {
                PresentOrLate = e.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Present || r.AttendanceStatus == AttendanceStatus.Late),
                Total = e.AttendanceRecords.Count()
            })
            .ToArrayAsync(cancellationToken);

        var atRiskCount = studentAttendanceCounts.Count(s => s.Total > 0 && (decimal)s.PresentOrLate * 100m / s.Total < 75m);
        if (atRiskCount > 0)
        {
            notifications.Add(new SystemNotificationDto
            {
                Id = "at-risk-students",
                Severity = "warning",
                Title = "Low Attendance Alert",
                Message = $"{atRiskCount} student enrollment(s) are currently below 75% attendance.",
                TargetRoute = "/instructor/students"
            });
        }

        return new InstructorDashboardDto
        {
            MyCourses = assignedOfferingIds.Length,
            TotalStudents = distinctStudentsCount,
            UpcomingClassesCount = candidateScheduleDates.Length,
            OpenSessionsCount = openSessionsCount,
            AttendanceRatePercent = attendanceRate,
            Profile = new InstructorProfileSummaryDto
            {
                InstructorId = instructor.InstructorId,
                EmployeeNumber = instructor.EmployeeNumber,
                FullName = $"{instructor.User.FirstName} {instructor.User.LastName}",
                DepartmentName = instructor.Department.DepartmentName
            },
            RecentActivities = recentActivities,
            UpcomingClasses = upcomingClasses,
            Notifications = notifications
        };
    }

    public async Task<IReadOnlyCollection<InstructorCourseOfferingDto>> GetAssignedCoursesAsync(
        int instructorId,
        int? semesterId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CourseOfferingInstructors
            .AsNoTracking()
            .Where(coi => coi.InstructorId == instructorId);

        if (semesterId.HasValue)
        {
            query = query.Where(coi => coi.CourseOffering.SemesterId == semesterId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(coi => coi.CourseOffering.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(coi =>
                coi.CourseOffering.Course.CourseCode.ToLower().Contains(term)
                || coi.CourseOffering.Course.CourseTitle.ToLower().Contains(term)
                || coi.CourseOffering.OfferingCode.ToLower().Contains(term)
                || coi.CourseOffering.Section.SectionName.ToLower().Contains(term));
        }

        var rows = await query
            .OrderByDescending(coi => coi.CourseOffering.IsActive)
            .ThenBy(coi => coi.CourseOffering.Course.CourseCode)
            .Select(coi => new
            {
                coi.CourseOfferingId,
                coi.CourseOffering.CourseId,
                coi.CourseOffering.Course.CourseCode,
                coi.CourseOffering.Course.CourseTitle,
                coi.CourseOffering.Course.CreditHours,
                coi.CourseOffering.SemesterId,
                SemesterName = coi.CourseOffering.Semester.SemesterName,
                coi.CourseOffering.SectionId,
                SectionName = coi.CourseOffering.Section.SectionName,
                BatchName = coi.CourseOffering.Section.Batch.BatchName,
                DepartmentName = coi.CourseOffering.Course.Department.DepartmentName,
                coi.CourseOffering.OfferingCode,
                coi.IsPrimary,
                coi.CourseOffering.IsActive,
                EnrolledCount = coi.CourseOffering.Enrollments.Count(e => e.EnrollmentStatus == EnrollmentStatus.Enrolled),
                ScheduleCount = coi.CourseOffering.ClassSchedules.Count(cs => cs.IsActive),
                TotalSessions = coi.CourseOffering.ClassSchedules.SelectMany(cs => cs.AttendanceSessions).Count(),
                CompletedSessions = coi.CourseOffering.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .Count(s => s.SessionStatus == SessionStatus.Completed),
                PresentOrLate = coi.CourseOffering.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .SelectMany(s => s.AttendanceRecords)
                    .Count(r => r.AttendanceStatus == AttendanceStatus.Present || r.AttendanceStatus == AttendanceStatus.Late),
                TotalAttendanceRecords = coi.CourseOffering.ClassSchedules
                    .SelectMany(cs => cs.AttendanceSessions)
                    .SelectMany(s => s.AttendanceRecords)
                    .Count()
            })
            .ToArrayAsync(cancellationToken);

        return rows.Select(r => new InstructorCourseOfferingDto
        {
            CourseOfferingId = r.CourseOfferingId,
            CourseId = r.CourseId,
            CourseCode = r.CourseCode,
            CourseTitle = r.CourseTitle,
            CreditHours = r.CreditHours,
            SemesterId = r.SemesterId,
            SemesterName = r.SemesterName,
            SectionId = r.SectionId,
            SectionName = r.SectionName,
            BatchName = r.BatchName,
            DepartmentName = r.DepartmentName,
            OfferingCode = r.OfferingCode,
            IsPrimary = r.IsPrimary,
            IsActive = r.IsActive,
            EnrolledStudentCount = r.EnrolledCount,
            ScheduleCount = r.ScheduleCount,
            TotalSessions = r.TotalSessions,
            CompletedSessions = r.CompletedSessions,
            AttendanceRatePercent = r.TotalAttendanceRecords > 0
                ? Math.Round((decimal)r.PresentOrLate * 100m / r.TotalAttendanceRecords, 1)
                : 0m
        }).ToArray();
    }

    public async Task<InstructorCourseDetailDto?> GetAssignedCourseDetailAsync(
        int instructorId,
        int courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var courses = await GetAssignedCoursesAsync(instructorId, null, null, null, cancellationToken);
        var course = courses.FirstOrDefault(c => c.CourseOfferingId == courseOfferingId);
        if (course is null)
        {
            return null;
        }

        var instructors = await _dbContext.CourseOfferingInstructors
            .AsNoTracking()
            .Where(coi => coi.CourseOfferingId == courseOfferingId)
            .OrderByDescending(coi => coi.IsPrimary)
            .ThenBy(coi => coi.Instructor.User.FirstName)
            .Select(coi => new OfferingInstructorDto
            {
                InstructorId = coi.InstructorId,
                EmployeeNumber = coi.Instructor.EmployeeNumber,
                FullName = coi.Instructor.User.FirstName + " " + coi.Instructor.User.LastName,
                IsPrimary = coi.IsPrimary,
                AssignedAt = coi.AssignedAt
            })
            .ToArrayAsync(cancellationToken);

        var schedules = await GetSchedulesAsync(instructorId, courseOfferingId, null, null, cancellationToken);
        var students = await GetMyStudentsAsync(instructorId, courseOfferingId, null, cancellationToken);

        return new InstructorCourseDetailDto
        {
            Course = course,
            Instructors = instructors,
            Schedules = schedules,
            EnrolledStudents = students
        };
    }

    public async Task<IReadOnlyCollection<InstructorEnrolledStudentDto>> GetMyStudentsAsync(
        int instructorId,
        int? courseOfferingId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseOffering.CourseOfferingInstructors.Any(coi => coi.InstructorId == instructorId));

        if (courseOfferingId.HasValue)
        {
            query = query.Where(e => e.CourseOfferingId == courseOfferingId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.Student.StudentNumber.ToLower().Contains(term)
                || e.Student.FirstName.ToLower().Contains(term)
                || e.Student.LastName.ToLower().Contains(term)
                || e.CourseOffering.Course.CourseCode.ToLower().Contains(term));
        }

        var rows = await query
            .OrderBy(e => e.CourseOffering.Course.CourseCode)
            .ThenBy(e => e.Student.StudentNumber)
            .Select(e => new
            {
                e.EnrollmentId,
                e.CourseOfferingId,
                e.CourseOffering.OfferingCode,
                e.CourseOffering.Course.CourseCode,
                e.CourseOffering.Course.CourseTitle,
                SectionName = e.CourseOffering.Section.SectionName,
                e.StudentId,
                e.Student.StudentNumber,
                StudentFullName = e.Student.FirstName + " " + e.Student.LastName,
                EnrollmentStatus = e.EnrollmentStatus.ToString(),
                e.EnrollmentDate,
                PresentCount = e.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Present),
                AbsentCount = e.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Absent),
                LateCount = e.AttendanceRecords.Count(r => r.AttendanceStatus == AttendanceStatus.Late)
            })
            .ToArrayAsync(cancellationToken);

        return rows.Select(r =>
        {
            var total = r.PresentCount + r.AbsentCount + r.LateCount;
            var rate = total > 0 ? Math.Round((decimal)(r.PresentCount + r.LateCount) * 100m / total, 1) : 0m;
            return new InstructorEnrolledStudentDto
            {
                EnrollmentId = r.EnrollmentId,
                CourseOfferingId = r.CourseOfferingId,
                OfferingCode = r.OfferingCode,
                CourseCode = r.CourseCode,
                CourseTitle = r.CourseTitle,
                SectionName = r.SectionName,
                StudentId = r.StudentId,
                StudentNumber = r.StudentNumber,
                StudentFullName = r.StudentFullName,
                EnrollmentStatus = r.EnrollmentStatus,
                EnrollmentDate = r.EnrollmentDate,
                PresentCount = r.PresentCount,
                AbsentCount = r.AbsentCount,
                LateCount = r.LateCount,
                TotalMarkedSessions = total,
                AttendanceRatePercent = rate
            };
        }).ToArray();
    }

    public async Task<int?> GetEnrollmentOfferingIdAsync(int enrollmentId, CancellationToken cancellationToken = default)
    {
        var result = await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => e.EnrollmentId == enrollmentId)
            .Select(e => (int?)e.CourseOfferingId)
            .FirstOrDefaultAsync(cancellationToken);
        return result;
    }

    public async Task<InstructorStudentAttendanceHistoryDto?> GetStudentAttendanceHistoryAsync(
        int instructorId,
        int enrollmentId,
        CancellationToken cancellationToken = default)
    {
        var enrollment = await _dbContext.Enrollments
            .AsNoTracking()
            .Where(e => e.EnrollmentId == enrollmentId
                        && e.CourseOffering.CourseOfferingInstructors.Any(coi => coi.InstructorId == instructorId))
            .Select(e => new
            {
                e.EnrollmentId,
                e.CourseOfferingId,
                e.CourseOffering.OfferingCode,
                e.CourseOffering.Course.CourseCode,
                e.CourseOffering.Course.CourseTitle,
                SectionName = e.CourseOffering.Section.SectionName,
                e.StudentId,
                e.Student.StudentNumber,
                StudentFullName = e.Student.FirstName + " " + e.Student.LastName,
                EnrollmentStatus = e.EnrollmentStatus.ToString()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (enrollment is null)
        {
            return null;
        }

        var sessions = await _dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.EnrollmentId == enrollmentId)
            .OrderByDescending(r => r.AttendanceSession.SessionDate)
            .ThenByDescending(r => r.AttendanceSession.StartTime)
            .Select(r => new InstructorStudentAttendanceHistoryItemDto
            {
                AttendanceSessionId = r.AttendanceSessionId,
                AttendanceRecordId = r.AttendanceRecordId,
                SessionDate = r.AttendanceSession.SessionDate,
                StartTime = r.AttendanceSession.StartTime,
                EndTime = r.AttendanceSession.EndTime,
                Room = r.AttendanceSession.ClassSchedule.Room,
                SessionStatus = r.AttendanceSession.SessionStatus.ToString(),
                AttendanceStatus = r.AttendanceStatus.ToString(),
                Remarks = r.Remarks,
                MarkedAt = r.MarkedAt,
                ChangesCount = r.AttendanceChanges.Count
            })
            .ToArrayAsync(cancellationToken);

        var present = sessions.Count(s => s.AttendanceStatus == nameof(AttendanceStatus.Present));
        var absent = sessions.Count(s => s.AttendanceStatus == nameof(AttendanceStatus.Absent));
        var late = sessions.Count(s => s.AttendanceStatus == nameof(AttendanceStatus.Late));
        var total = present + absent + late;
        var rate = total > 0 ? Math.Round((decimal)(present + late) * 100m / total, 1) : 0m;

        return new InstructorStudentAttendanceHistoryDto
        {
            EnrollmentId = enrollment.EnrollmentId,
            CourseOfferingId = enrollment.CourseOfferingId,
            CourseCode = enrollment.CourseCode,
            CourseTitle = enrollment.CourseTitle,
            OfferingCode = enrollment.OfferingCode,
            SectionName = enrollment.SectionName,
            StudentId = enrollment.StudentId,
            StudentNumber = enrollment.StudentNumber,
            StudentFullName = enrollment.StudentFullName,
            EnrollmentStatus = enrollment.EnrollmentStatus,
            PresentCount = present,
            AbsentCount = absent,
            LateCount = late,
            AttendanceRatePercent = rate,
            Sessions = sessions
        };
    }
}
