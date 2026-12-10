using AmeSensible.Domain.Exceptions;

namespace AmeSensible.Domain.ValueObjects;

/// <summary>
/// AS — Âme Sensible. Every authenticated member is an AS; some of them are also INT (intermediary role).
/// The identity lives in the IDP (Keycloak): the domain only keeps a reference and a display name snapshot.
/// </summary>
public sealed class SensitiveSoul : ValueObject
{
    public const int DisplayNameMaxLength = 100;

    public SensitiveSoul(string id, string displayName)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new DomainException("sensitive-soul.id-required", "A Sensitive Soul must have an identifier.");

        Id = id;
        DisplayName = string.IsNullOrWhiteSpace(displayName)
            ? "?"
            : displayName.Trim()[..Math.Min(displayName.Trim().Length, DisplayNameMaxLength)];
    }

    public string Id { get; private set; }

    public string DisplayName { get; private set; }

    public bool Is(string userId) => Id == userId;

    // Equality is based on the identity only: the display name is a snapshot.
    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Id;
    }
}
