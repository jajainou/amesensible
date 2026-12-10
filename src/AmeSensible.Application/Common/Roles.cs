namespace AmeSensible.Application.Common;

/// <summary>
/// Realm roles defined in the IDP.
/// </summary>
public static class Roles
{
    /// <summary>Default role of every member (AS).</summary>
    public const string SensitiveSoul = "sensitive-soul";

    /// <summary>INT — validated by an administrator.</summary>
    public const string Intermediary = "intermediary";

    /// <summary>Administrator / moderator.</summary>
    public const string Admin = "admin";
}
