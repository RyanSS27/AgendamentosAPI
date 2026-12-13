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
}