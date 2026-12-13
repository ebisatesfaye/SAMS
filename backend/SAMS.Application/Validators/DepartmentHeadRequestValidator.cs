using SAMS.Application.DTOs;

namespace SAMS.Application.Validators;

public static class DepartmentHeadRequestValidator
{
    public static IReadOnlyCollection<string> ValidateAcademicYear(CreateAcademicYearRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.YearName))
        {
            errors.Add("YearName is required.");
        }
        else if (request.YearName.Trim().Length > 20)
        {
            errors.Add("YearName must not exceed 20 characters.");
        }

        if (request.EndDate <= request.StartDate)
        {
            errors.Add("EndDate must be later than StartDate.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateBatch(SaveBatchRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (request.AcademicYearId <= 0)
        {
            errors.Add("AcademicYearId must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(request.BatchName))
        {
            errors.Add("BatchName is required.");
        }
        else if (request.BatchName.Trim().Length > 50)
        {
            errors.Add("BatchName must not exceed 50 characters.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateSection(SaveSectionRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (request.BatchId <= 0)
        {
            errors.Add("BatchId must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(request.SectionName))
        {
            errors.Add("SectionName is required.");
        }
        else if (request.SectionName.Trim().Length > 30)
        {
            errors.Add("SectionName must not exceed 30 characters.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateSemester(SaveSemesterRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (request.AcademicYearId <= 0)
        {
            errors.Add("AcademicYearId must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(request.SemesterName))
        {
            errors.Add("SemesterName is required.");
        }
        else if (request.SemesterName.Trim().Length > 30)
        {
            errors.Add("SemesterName must not exceed 30 characters.");
        }

        if (request.EndDate <= request.StartDate)
        {
            errors.Add("EndDate must be later than StartDate.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateStudent(SaveStudentRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.StudentNumber))
        {
            errors.Add("StudentNumber is required.");
        }
        else if (request.StudentNumber.Trim().Length > 30)
        {
            errors.Add("StudentNumber must not exceed 30 characters.");
        }

        ValidationHelpers.ValidateNameAndPhoneFields(
            errors,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            phoneNumber: null);

        if (request.SectionId <= 0)
        {
            errors.Add("SectionId must be a positive integer.");
        }

        if (request.EnrollmentDate == default)
        {
            errors.Add("EnrollmentDate is required.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateCreateInstructor(CreateInstructorRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        ValidationHelpers.ValidateUserProfileFields(
            errors,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            departmentId: null);

        if (string.IsNullOrWhiteSpace(request.EmployeeNumber))
        {
            errors.Add("EmployeeNumber is required.");
        }
        else if (request.EmployeeNumber.Trim().Length > 30)
        {
            errors.Add("EmployeeNumber must not exceed 30 characters.");
        }

        if (!string.IsNullOrWhiteSpace(request.InitialPassword))
        {
            ValidationHelpers.ValidatePasswordStrength(errors, request.InitialPassword, "InitialPassword");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateUpdateInstructor(UpdateInstructorRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        ValidationHelpers.ValidateUserProfileFields(
            errors,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            departmentId: null);

        if (string.IsNullOrWhiteSpace(request.EmployeeNumber))
        {
            errors.Add("EmployeeNumber is required.");
        }
        else if (request.EmployeeNumber.Trim().Length > 30)
        {
            errors.Add("EmployeeNumber must not exceed 30 characters.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateCourse(SaveCourseRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.CourseCode))
        {
            errors.Add("CourseCode is required.");
        }
        else if (request.CourseCode.Trim().Length > 20)
        {
            errors.Add("CourseCode must not exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.CourseTitle))
        {
            errors.Add("CourseTitle is required.");
        }
        else if (request.CourseTitle.Trim().Length > 150)
        {
            errors.Add("CourseTitle must not exceed 150 characters.");
        }

        if (request.CreditHours <= 0)
        {
            errors.Add("CreditHours must be greater than zero.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateCourseOffering(SaveCourseOfferingRequestDto? request)
    {
        if (request is null) return new[] { "Request body is required." };
        var errors = new List<string>();

        if (request.CourseId <= 0) errors.Add("CourseId must be a positive integer.");
        if (request.SemesterId <= 0) errors.Add("SemesterId must be a positive integer.");
        if (request.SectionId <= 0) errors.Add("SectionId must be a positive integer.");

        if (string.IsNullOrWhiteSpace(request.OfferingCode))
        {
            errors.Add("OfferingCode is required.");
        }
        else if (request.OfferingCode.Trim().Length > 30)
        {
            errors.Add("OfferingCode must not exceed 30 characters.");
        }

        return errors;
    }
}

