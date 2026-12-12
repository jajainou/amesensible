using AmeSensible.Domain.Exceptions;

namespace AmeSensible.Domain.ValueObjects;

/// <summary>
/// Official number of an organization (BCE, SIRET, RNA, KvK, Handelsregister…). Only its shape is checked, as the
/// registers differ from one country to another: an administrator verifies it.
/// </summary>
public static class RegistrationNumber
{
    public const int MinLength = 6;
    public const int MaxLength = 20;

    /// <summary>Same number, whatever the way it is written: « BE 0403.170.701 » → « 0403170701 ».</summary>
    public static string Normalize(string number)
    {
        ArgumentNullException.ThrowIfNull(number);

        var normalized = string.Concat(number.Where(c => !char.IsWhiteSpace(c) && c is not ('.' or '-' or '/'))).ToUpperInvariant();
        // The country prefix of the Belgian numbers is optional.
        if (normalized.Length == 12 && normalized.StartsWith("BE", StringComparison.Ordinal))
            normalized = normalized[2..];

        if (normalized.Length is < MinLength or > MaxLength
            || !normalized.All(char.IsAsciiLetterOrDigit)
            || normalized.Count(char.IsAsciiDigit) < 4)
            throw new DomainException("intermediary-application.registration-number-invalid", "The registration number is invalid.");
        return normalized;
    }
}
