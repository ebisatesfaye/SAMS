using System.Net.Mail;

namespace SAMS.Application.Validators;

internal static class ValidationHelpers
{
    public static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email.Trim());
            return string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static void ValidateNameAndPhoneFields(
        List<string> errors,
        string firstName,
        string? middleName,
        string lastName,
        string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            errors.Add("FirstName is required.");
        }
        else if (firstName.Trim().Length > 50)
        {
            errors.Add("FirstName must not exceed 50 characters.");
        }

        if (!string.IsNullOrWhiteSpace(middleName) && middleName.Trim().Length > 50)
        {
            errors.Add("MiddleName must not exceed 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            errors.Add("LastName is required.");
        }
        else if (lastName.Trim().Length > 50)
        {
            errors.Add("LastName must not exceed 50 characters.");
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber) && phoneNumber.Trim().Length > 20)
        {
            errors.Add("PhoneNumber must not exceed 20 characters.");
        }
    }

    public static void ValidateUserProfileFields(
        List<string> errors,
        string firstName,
        string? middleName,
        string lastName,
        string email,
        string? phoneNumber,
        int? departmentId)
    {
        ValidateNameAndPhoneFields(errors, firstName, middleName, lastName, phoneNumber);

        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add("Email is required.");
        }
        else if (email.Trim().Length > 150)
        {
            errors.Add("Email must not exceed 150 characters.");
        }
        else if (!IsValidEmail(email))
        {
            errors.Add("Email must be a valid email address.");
        }

        if (departmentId.HasValue && departmentId.Value <= 0)
        {
            errors.Add("DepartmentId must be a positive integer.");
        }
    }

    public static void ValidatePasswordStrength(List<string> errors, string password, string fieldName = "Password")
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add($"{fieldName} is required.");
            return;
        }

        if (password.Length < 8)
        {
            errors.Add($"{fieldName} must be at least 8 characters long.");
        }

        if (password.Length > 128)
        {
            errors.Add($"{fieldName} must not exceed 128 characters.");
        }
    }
}

