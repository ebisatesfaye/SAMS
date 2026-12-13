using SAMS.Application.DTOs;

namespace SAMS.Application.Validators;

public static class UserRequestValidator
{
    public static IReadOnlyCollection<string> ValidateCreate(CreateUserRequestDto? request)
    {
        if (request is null)
        {
            return new[] { "Request body is required." };
        }

        var errors = new List<string>();

        ValidationHelpers.ValidateUserProfileFields(
            errors,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.DepartmentId);

        ValidationHelpers.ValidatePasswordStrength(errors, request.Password);

        if (request.RoleIds is not null && request.RoleIds.Any(id => id <= 0))
        {
            errors.Add("All RoleIds must be positive integers.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateUpdate(UpdateUserRequestDto? request)
    {
        if (request is null)
        {
            return new[] { "Request body is required." };
        }

        var errors = new List<string>();

        ValidationHelpers.ValidateUserProfileFields(
            errors,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.DepartmentId);

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateChangePassword(ChangePasswordRequestDto? request)
    {
        if (request is null)
        {
            return new[] { "Request body is required." };
        }

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            errors.Add("CurrentPassword is required.");
        }

        ValidationHelpers.ValidatePasswordStrength(errors, request.NewPassword, "NewPassword");

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            errors.Add("ConfirmPassword must match NewPassword.");
        }

        if (!string.IsNullOrWhiteSpace(request.CurrentPassword)
            && string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            errors.Add("NewPassword must be different from CurrentPassword.");
        }

        return errors;
    }

    public static IReadOnlyCollection<string> ValidateUpdateSelfProfile(UpdateProfileRequestDto? request)
    {
        if (request is null)
        {
            return new[] { "Request body is required." };
        }

        var errors = new List<string>();
        ValidationHelpers.ValidateNameAndPhoneFields(
            errors,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.PhoneNumber);

        return errors;
    }
}

