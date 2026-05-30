using System.Text.RegularExpressions;

namespace ITInventorySystem.Helpers;

public static class ValidationHelper
{
    public static bool IsRequired(string? value)
    {
        return !string.IsNullOrWhiteSpace(value);
    }

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true;

        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsValidDate(DateTime? date)
    {
        return date.HasValue && date.Value > DateTime.MinValue;
    }

    public static bool MaxLength(string? value, int maxLength)
    {
        return string.IsNullOrEmpty(value) || value.Length <= maxLength;
    }

    public static bool IsValidSerialNumber(string? serialNumber)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
            return true;

        return serialNumber.Length >= 3 && serialNumber.Length <= 255;
    }

    public static string GetValidationErrors(string? requiredField, string? email, int maxLengthValue, int maxLength)
    {
        var errors = new List<string>();

        if (!IsRequired(requiredField))
            errors.Add("This field is required");

        if (!IsValidEmail(email))
            errors.Add("Invalid email format");

        if (!MaxLength(requiredField, maxLength))
            errors.Add($"Maximum length is {maxLength} characters");

        return string.Join(", ", errors);
    }
}
