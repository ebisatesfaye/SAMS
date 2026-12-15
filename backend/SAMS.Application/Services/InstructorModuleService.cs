using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class InstructorModuleService : IInstructorModuleService
{
    private readonly IInstructorRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public InstructorModuleService(
        IInstructorRepository repository,
        IUserRepository userRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _userRepository = userRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    private async Task<Instructor> ResolveActiveInstructorAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: false, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AppException("Authenticated user account is unavailable.", 401);
        }

        var hasInstructorRole = user.UserRoles.Any(ur =>
            string.Equals(ur.Role.RoleName, SystemRole.Instructor, StringComparison.OrdinalIgnoreCase));

        if (!hasInstructorRole)
        {
            throw new AppException("Instructor role is required to perform this action.", 403);
        }

        var instructor = await _repository.GetInstructorByUserIdAsync(userId, cancellationToken);
        if (instructor is null || !instructor.IsActive || !instructor.Department.IsActive)
        {
            throw new AppException("Your instructor profile is inactive or unavailable.", 403);
        }

        return instructor;
    }

    private async Task EnsureOfferingOwnershipAsync(
        int instructorId,
        int courseOfferingId,
        CancellationToken cancellationToken)
    {
        var assigned = await _repository.IsInstructorAssignedToOfferingAsync(instructorId, courseOfferingId, cancellationToken);
        if (!assigned)
        {
            throw new AppException("You are not assigned to this course offering.", 403);
        }
    }

    public async Task<InstructorDashboardDto> GetDashboardAsync(int actingUserId, CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        return await _repository.GetDashboardAsync(instructor, cancellationToken);
    }

    public async Task<IReadOnlyCollection<InstructorCourseOfferingDto>> GetAssignedCoursesAsync(
        int actingUserId,
        int? semesterId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        return await _repository.GetAssignedCoursesAsync(instructor.InstructorId, semesterId, search, isActive, cancellationToken);
    }

    public async Task<InstructorCourseDetailDto> GetAssignedCourseDetailAsync(
        int actingUserId,
        int courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        await EnsureOfferingOwnershipAsync(instructor.InstructorId, courseOfferingId, cancellationToken);

        return await _repository.GetAssignedCourseDetailAsync(instructor.InstructorId, courseOfferingId, cancellationToken)
            ?? throw new AppException("Course offering not found.", 404);
    }

    public async Task<IReadOnlyCollection<InstructorEnrolledStudentDto>> GetMyStudentsAsync(
        int actingUserId,
        int? courseOfferingId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        if (courseOfferingId.HasValue)
        {
            await EnsureOfferingOwnershipAsync(instructor.InstructorId, courseOfferingId.Value, cancellationToken);
        }

        return await _repository.GetMyStudentsAsync(instructor.InstructorId, courseOfferingId, search, cancellationToken);
    }

    public async Task<InstructorStudentAttendanceHistoryDto> GetStudentAttendanceHistoryAsync(
        int actingUserId,
        int enrollmentId,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var courseOfferingId = await _repository.GetEnrollmentOfferingIdAsync(enrollmentId, cancellationToken)
            ?? throw new AppException("Student enrollment not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, courseOfferingId, cancellationToken);

        return await _repository.GetStudentAttendanceHistoryAsync(instructor.InstructorId, enrollmentId, cancellationToken)
            ?? throw new AppException("Student enrollment not found.", 404);
    }

    public async Task<IReadOnlyCollection<InstructorClassScheduleDto>> GetSchedulesAsync(
        int actingUserId,
        int? courseOfferingId = null,
        byte? dayOfWeek = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        if (courseOfferingId.HasValue)
        {
            await EnsureOfferingOwnershipAsync(instructor.InstructorId, courseOfferingId.Value, cancellationToken);
        }

        return await _repository.GetSchedulesAsync(instructor.InstructorId, courseOfferingId, dayOfWeek, isActive, cancellationToken);
    }

    public async Task<InstructorClassScheduleDto> CreateScheduleAsync(
        int actingUserId,
        SaveClassScheduleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var errors = InstructorRequestValidator.ValidateCreateSchedule(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var offering = await _repository.GetCourseOfferingAsync(request.CourseOfferingId, cancellationToken)
            ?? throw new AppException("Course offering not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, offering.CourseOfferingId, cancellationToken);

        if (!offering.IsActive)
        {
            throw new AppException("Cannot add a class schedule to an inactive course offering.", 400);
        }

        var conflictMessage = await _repository.FindScheduleConflictAsync(
            offering.CourseOfferingId,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.Room,
            request.EffectiveFrom,
            request.EffectiveTo,
            null,
            cancellationToken);

        if (!string.IsNullOrEmpty(conflictMessage))
        {
            throw new AppException(conflictMessage, 409);
        }

        var schedule = new ClassSchedule
        {
            CourseOfferingId = offering.CourseOfferingId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Room = string.IsNullOrWhiteSpace(request.Room) ? null : request.Room.Trim(),
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            IsActive = true
        };

        await _repository.AddScheduleAsync(schedule, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var created = await _repository.GetSchedulesAsync(instructor.InstructorId, offering.CourseOfferingId, null, null, cancellationToken);
        return created.First(s => s.ScheduleId == schedule.ScheduleId);
    }

    public async Task<InstructorClassScheduleDto> UpdateScheduleAsync(
        int actingUserId,
        int scheduleId,
        UpdateClassScheduleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var errors = InstructorRequestValidator.ValidateUpdateSchedule(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var schedule = await _repository.GetScheduleWithOfferingAsync(scheduleId, asTracking: true, cancellationToken)
            ?? throw new AppException("Class schedule not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, schedule.CourseOfferingId, cancellationToken);

        var conflictMessage = await _repository.FindScheduleConflictAsync(
            schedule.CourseOfferingId,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.Room,
            request.EffectiveFrom,
            request.EffectiveTo,
            schedule.ScheduleId,
            cancellationToken);

        if (!string.IsNullOrEmpty(conflictMessage))
        {
            throw new AppException(conflictMessage, 409);
        }

        schedule.DayOfWeek = request.DayOfWeek;
        schedule.StartTime = request.StartTime;
        schedule.EndTime = request.EndTime;
        schedule.Room = string.IsNullOrWhiteSpace(request.Room) ? null : request.Room.Trim();
        schedule.EffectiveFrom = request.EffectiveFrom;
        schedule.EffectiveTo = request.EffectiveTo;

        await _repository.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetSchedulesAsync(instructor.InstructorId, schedule.CourseOfferingId, null, null, cancellationToken);
        return updated.First(s => s.ScheduleId == schedule.ScheduleId);
    }

    public async Task<InstructorClassScheduleDto> SetScheduleActiveAsync(
        int actingUserId,
        int scheduleId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var schedule = await _repository.GetScheduleWithOfferingAsync(scheduleId, asTracking: true, cancellationToken)
            ?? throw new AppException("Class schedule not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, schedule.CourseOfferingId, cancellationToken);

        if (isActive)
        {
            var conflictMessage = await _repository.FindScheduleConflictAsync(
                schedule.CourseOfferingId,
                schedule.DayOfWeek,
                schedule.StartTime,
                schedule.EndTime,
                schedule.Room,
                schedule.EffectiveFrom,
                schedule.EffectiveTo,
                schedule.ScheduleId,
                cancellationToken);

            if (!string.IsNullOrEmpty(conflictMessage))
            {
                throw new AppException($"Cannot reactivate schedule. {conflictMessage}", 409);
            }
        }

        schedule.IsActive = isActive;
        await _repository.SaveChangesAsync(cancellationToken);

        var updated = await _repository.GetSchedulesAsync(instructor.InstructorId, schedule.CourseOfferingId, null, null, cancellationToken);
        return updated.First(s => s.ScheduleId == schedule.ScheduleId);
    }

    public async Task<InstructorAttendanceSessionDetailDto> CreateAttendanceSessionAsync(
        int actingUserId,
        CreateAttendanceSessionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var errors = InstructorRequestValidator.ValidateCreateSession(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var schedule = await _repository.GetScheduleWithOfferingAsync(request.ScheduleId, asTracking: false, cancellationToken)
            ?? throw new AppException("Class schedule not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, schedule.CourseOfferingId, cancellationToken);

        if (!schedule.IsActive || !schedule.CourseOffering.IsActive)
        {
            throw new AppException("Cannot start attendance for an inactive class schedule or course offering.", 400);
        }

        if (request.SessionDate < schedule.EffectiveFrom
            || (schedule.EffectiveTo.HasValue && request.SessionDate > schedule.EffectiveTo.Value))
        {
            throw new AppException("Selected session date falls outside the class schedule effective date range.", 400);
        }

        if (await _repository.AttendanceSessionExistsAsync(schedule.ScheduleId, request.SessionDate, cancellationToken))
        {
            throw new AppException("An attendance session already exists for this class schedule and date.", 409);
        }

        var enrollmentIds = await _repository.GetEnrolledEnrollmentIdsAsync(schedule.CourseOfferingId, cancellationToken);
        if (enrollmentIds.Count == 0)
        {
            throw new AppException("Cannot start an attendance session because no enrolled students belong to this course offering.", 400);
        }

        var now = _dateTimeProvider.UtcNow;
        var session = new AttendanceSession
        {
            ScheduleId = schedule.ScheduleId,
            InstructorId = instructor.InstructorId,
            SessionDate = request.SessionDate,
            StartTime = request.StartTime ?? schedule.StartTime,
            SessionStatus = SessionStatus.Open,
            CreatedAt = now
        };

        await _repository.AddAttendanceSessionAsync(session, cancellationToken);

        var initialRecords = enrollmentIds
            .Distinct()
            .Select(enrollmentId => new AttendanceRecord
            {
                AttendanceSession = session,
                EnrollmentId = enrollmentId,
                AttendanceStatus = AttendanceStatus.Present,
                MarkedAt = now
            });

        await _repository.AddAttendanceRecordsRangeAsync(initialRecords, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return await _repository.GetAttendanceSessionDetailAsync(instructor.InstructorId, session.AttendanceSessionId, cancellationToken)
            ?? throw new AppException("Unable to load created attendance session.", 500);
    }

    public async Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(
        int actingUserId,
        int? courseOfferingId = null,
        int? scheduleId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        SessionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        if (courseOfferingId.HasValue)
        {
            await EnsureOfferingOwnershipAsync(instructor.InstructorId, courseOfferingId.Value, cancellationToken);
        }

        if (scheduleId.HasValue)
        {
            var schedule = await _repository.GetScheduleWithOfferingAsync(scheduleId.Value, asTracking: false, cancellationToken)
                ?? throw new AppException("Class schedule not found.", 404);
            await EnsureOfferingOwnershipAsync(instructor.InstructorId, schedule.CourseOfferingId, cancellationToken);
        }

        return await _repository.GetAttendanceSessionsAsync(
            instructor.InstructorId, courseOfferingId, scheduleId, fromDate, toDate, status, cancellationToken);
    }

    public async Task<InstructorAttendanceSessionDetailDto> GetAttendanceSessionDetailAsync(
        int actingUserId,
        int sessionId,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var session = await _repository.GetAttendanceSessionWithRecordsAsync(sessionId, asTracking: false, cancellationToken)
            ?? throw new AppException("Attendance session not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, session.ClassSchedule.CourseOfferingId, cancellationToken);

        return await _repository.GetAttendanceSessionDetailAsync(instructor.InstructorId, sessionId, cancellationToken)
            ?? throw new AppException("Attendance session not found.", 404);
    }

    public async Task<InstructorAttendanceSessionDetailDto> SaveAttendanceRecordsAsync(
        int actingUserId,
        int sessionId,
        SaveAttendanceSessionRecordsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var errors = InstructorRequestValidator.ValidateSaveRecords(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var session = await _repository.GetAttendanceSessionWithRecordsAsync(sessionId, asTracking: true, cancellationToken)
            ?? throw new AppException("Attendance session not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, session.ClassSchedule.CourseOfferingId, cancellationToken);

        if (session.SessionStatus != SessionStatus.Open)
        {
            throw new AppException("Completed attendance sessions cannot be modified directly. Use attendance correction instead.", 400);
        }

        var recordMap = session.AttendanceRecords.ToDictionary(r => r.AttendanceRecordId);
        foreach (var item in request.Records)
        {
            if (!recordMap.ContainsKey(item.AttendanceRecordId))
            {
                throw new AppException($"Attendance record #{item.AttendanceRecordId} does not belong to this session.", 400);
            }
        }

        var now = _dateTimeProvider.UtcNow;
        foreach (var item in request.Records)
        {
            var record = recordMap[item.AttendanceRecordId];
            record.AttendanceStatus = item.AttendanceStatus;
            record.Remarks = string.IsNullOrWhiteSpace(item.Remarks) ? null : item.Remarks.Trim();
            record.MarkedAt = now;
        }

        if (request.CompleteSession)
        {
            session.SessionStatus = SessionStatus.Completed;
            session.CompletedAt = now;
            session.EndTime = request.EndTime ?? session.EndTime ?? session.ClassSchedule.EndTime;
        }

        await _repository.SaveChangesAsync(cancellationToken);

        return await _repository.GetAttendanceSessionDetailAsync(instructor.InstructorId, sessionId, cancellationToken)
            ?? throw new AppException("Attendance session not found.", 404);
    }

    public async Task<InstructorAttendanceSessionDetailDto> CompleteAttendanceSessionAsync(
        int actingUserId,
        int sessionId,
        TimeOnly? endTime = null,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var session = await _repository.GetAttendanceSessionWithRecordsAsync(sessionId, asTracking: true, cancellationToken)
            ?? throw new AppException("Attendance session not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, session.ClassSchedule.CourseOfferingId, cancellationToken);

        if (session.SessionStatus == SessionStatus.Completed)
        {
            throw new AppException("This attendance session is already completed.", 400);
        }

        var now = _dateTimeProvider.UtcNow;
        session.SessionStatus = SessionStatus.Completed;
        session.CompletedAt = now;
        session.EndTime = endTime ?? session.EndTime ?? session.ClassSchedule.EndTime;

        await _repository.SaveChangesAsync(cancellationToken);

        return await _repository.GetAttendanceSessionDetailAsync(instructor.InstructorId, sessionId, cancellationToken)
            ?? throw new AppException("Attendance session not found.", 404);
    }

    public async Task<InstructorAttendanceRecordDto> CorrectAttendanceRecordAsync(
        int actingUserId,
        int recordId,
        CorrectAttendanceRecordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        var errors = InstructorRequestValidator.ValidateCorrection(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var record = await _repository.GetAttendanceRecordWithSessionAndOfferingAsync(recordId, asTracking: true, cancellationToken)
            ?? throw new AppException("Attendance record not found.", 404);

        await EnsureOfferingOwnershipAsync(instructor.InstructorId, record.AttendanceSession.ClassSchedule.CourseOfferingId, cancellationToken);

        if (record.AttendanceStatus == request.NewStatus)
        {
            throw new AppException("The new attendance status must differ from the current recorded status.", 400);
        }

        var now = _dateTimeProvider.UtcNow;
        var previousStatus = record.AttendanceStatus;
        record.AttendanceStatus = request.NewStatus;
        record.MarkedAt = now;
        if (request.Remarks is not null)
        {
            record.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        }

        var change = new AttendanceChange
        {
            AttendanceRecordId = record.AttendanceRecordId,
            ChangedByUserId = actingUserId,
            PreviousStatus = previousStatus,
            NewStatus = request.NewStatus,
            ChangeReason = request.ChangeReason.Trim(),
            ChangedAt = now
        };

        await _repository.AddAttendanceChangeAsync(change, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return await _repository.GetAttendanceRecordDetailAsync(recordId, cancellationToken)
            ?? throw new AppException("Unable to load updated attendance record.", 500);
    }

    public async Task<InstructorAttendanceReportDto> GetAttendanceReportAsync(
        int actingUserId,
        int? courseOfferingId = null,
        int? semesterId = null,
        CancellationToken cancellationToken = default)
    {
        var instructor = await ResolveActiveInstructorAsync(actingUserId, cancellationToken);
        if (courseOfferingId.HasValue)
        {
            await EnsureOfferingOwnershipAsync(instructor.InstructorId, courseOfferingId.Value, cancellationToken);
        }

        return await _repository.GetAttendanceReportAsync(instructor.InstructorId, courseOfferingId, semesterId, cancellationToken);
    }
}

