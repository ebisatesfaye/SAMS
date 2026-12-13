using SAMS.Application.DTOs;
using SAMS.Core.Enums;

namespace SAMS.Application.Validators;

public static class InstructorRequestValidator
{
    public static IReadOnlyCollection<string> ValidateCreateSchedule(SaveClassScheduleRequestDto request)
    {
        var errors = new List<string>();
        if (request.CourseOfferingId <= 0) errors.Add("A valid course offering must be selected.");
        ValidateScheduleCore(request.DayOfWeek, request.StartTime, request.EndTime, request.Room, request.EffectiveFrom, request.EffectiveTo, errors);
        return errors;
    }

    public static IReadOnlyCollection<string> ValidateUpdateSchedule(UpdateClassScheduleRequestDto request)
    {
        var errors = new List<string>();
        ValidateScheduleCore(request.DayOfWeek, request.StartTime, request.EndTime, request.Room, request.EffectiveFrom, request.EffectiveTo, errors);
        return errors;
    }

    private static void ValidateScheduleCore(
        byte dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        string? room,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        List<string> errors)
    {
        if (dayOfWeek < 1 || dayOfWeek > 7)
        {
            errors.Add("DayOfWeek must be between 1 (Monday) and 7 (Sunday).");
        }

        if (endTime <= startTime)
        {
            errors.Add("Schedule end time must be later than start time.");
        }

        if (effectiveFrom == default)
        {
            errors.Add("EffectiveFrom date is required.");
        }

        if (effectiveTo.HasValue && effectiveTo.Value < effectiveFrom)
        {
            errors.Add("EffectiveTo date cannot be earlier than EffectiveFrom.");
        }

        if (!string.IsNullOrWhiteSpace(room) && room.Trim().Length > 50)
        {
            errors.Add("Room must not exceed 50 characters.");
        }
    }

    public static IReadOnlyCollection<string> ValidateCreateSession(CreateAttendanceSessionRequestDto request)
    {
        var errors = new List<string>();
        if (request.ScheduleId <= 0) errors.Add("A valid class schedule must be selected.");
        if (request.SessionDate == default) errors.Add("Session date is required.");
        return errors;
    }

    public static IReadOnlyCollection<string> ValidateSaveRecords(SaveAttendanceSessionRecordsRequestDto request)
    {
        var errors = new List<string>();
        if (request.Records is null || request.Records.Count == 0)
        {
            errors.Add("At least one attendance record must be supplied.");
            return errors;
        }

        var duplicateRecordIds = request.Records
            .GroupBy(r => r.AttendanceRecordId)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToArray();

        if (duplicateRecordIds.Length > 0)
        {
            errors.Add("Duplicate attendance record IDs were provided in the same request.");
        }

        foreach (var item in request.Records)
        {
            if (item.AttendanceRecordId <= 0)
            {
                errors.Add("AttendanceRecordId must be positive.");
            }

            if (!Enum.IsDefined(typeof(AttendanceStatus), item.AttendanceStatus))
            {
                errors.Add("AttendanceStatus must be Present, Absent, or Late.");
            }

            if (!string.IsNullOrWhiteSpace(item.Remarks) && item.Remarks.Trim().Length > 250)
            {
                errors.Add("Remarks must not exceed 250 characters.");
            }
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateCorrection(CorrectAttendanceRecordRequestDto request)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(typeof(AttendanceStatus), request.NewStatus))
        {
            errors.Add("NewStatus must be Present, Absent, or Late.");
        }

        if (string.IsNullOrWhiteSpace(request.ChangeReason))
        {
            errors.Add("A change reason is required for attendance correction.");
        }
        else if (request.ChangeReason.Trim().Length < 3 || request.ChangeReason.Trim().Length > 250)
        {
            errors.Add("Change reason must be between 3 and 250 characters.");
        }

        if (!string.IsNullOrWhiteSpace(request.Remarks) && request.Remarks.Trim().Length > 250)
        {
            errors.Add("Remarks must not exceed 250 characters.");
        }

        return errors;
    }
}

