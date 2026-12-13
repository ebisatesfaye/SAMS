using SAMS.Application.DTOs;

namespace SAMS.Application.Validators;

public static class AdminRequestValidator
{
    public static IReadOnlyCollection<string> ValidateCollege(string? code, string? name)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(code))
        {
            errors.Add("CollegeCode is required.");
        }
        else if (code.Trim().Length > 20)
        {
            errors.Add("CollegeCode must not exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("CollegeName is required.");
        }
        else if (name.Trim().Length > 150)
        {
            errors.Add("CollegeName must not exceed 150 characters.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateDepartment(int collegeId, string? code, string? name)
    {
        var errors = new List<string>();

        if (collegeId <= 0)
        {
            errors.Add("CollegeId must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            errors.Add("DepartmentCode is required.");
        }
        else if (code.Trim().Length > 20)
        {
            errors.Add("DepartmentCode must not exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("DepartmentName is required.");
        }
        else if (name.Trim().Length > 150)
        {
            errors.Add("DepartmentName must not exceed 150 characters.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateDepartmentHeadAssignment(AssignDepartmentHeadRequestDto? request)
    {
        if (request is null)
        {
            return new[] { "Request body is required." };
        }

        var errors = new List<string>();
        if (request.UserId <= 0)
        {
            errors.Add("UserId must be a positive integer.");
        }

        if (request.DepartmentId <= 0)
        {
            errors.Add("DepartmentId must be a positive integer.");
        }

        return errors;
    }
}

