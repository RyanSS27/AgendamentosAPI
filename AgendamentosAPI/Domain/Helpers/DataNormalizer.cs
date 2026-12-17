using System.Text.RegularExpressions;

namespace AgendamentosAPI.Domain.Helpers;

public static partial class DataNormalizer
{
    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigitsRegex();

    public static string NormalizeDigits(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        return NonDigitsRegex().Replace(input, string.Empty);
    }

    public static string NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return string.Empty;

        return email.Trim().ToLowerInvariant();
    }
    
    public static string? NormalizeTextForSearch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToLowerInvariant();
    }

    public static string? NormalizeDigitsOrNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string digits = NormalizeDigits(value);
        if (string.IsNullOrEmpty(digits))
        {
            return null;
        }

        return digits;
    }

    public static string? NormalizeEmailOrNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string normalized = NormalizeEmail(value);
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        return normalized;
    }
}