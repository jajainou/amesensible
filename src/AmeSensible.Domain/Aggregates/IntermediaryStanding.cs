using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// The trust given to an INT: how many donations it can have in its hands at the same time, and whether it is suspended.
/// The allowance grows with the donations actually distributed, so that hoarding donations to sell them does not pay off.
/// <para>The role itself lives in the IDP; a suspension is kept here to take effect at once, whatever the tokens already issued.</para>
/// </summary>
public sealed class IntermediaryStanding : AggregateRoot
{
    public const int ReasonMaxLength = 1000;
    public const int MaxCustomAllowance = 500;

    // Required by EF Core
    private IntermediaryStanding()
    {
    }

    public SensitiveSoul Intermediary { get; private set; } = null!;

    /// <summary>Allowance granted by an administrator (e.g. to a known association), instead of the progressive one.</summary>
    public int? CustomAllowance { get; private set; }

    /// <summary>When the INT committed itself not to sell the donations. Required to reserve.</summary>
    public DateTimeOffset? CharterAcceptedAt { get; private set; }

    public DateTimeOffset? SuspendedAt { get; private set; }
    public SensitiveSoul? SuspendedBy { get; private set; }
    public string? SuspensionReason { get; private set; }

    /// <summary>
    /// Written by each reservation: two simultaneous reservations conflict, so the allowance cannot be exceeded.
    /// </summary>
    public DateTimeOffset? LastReservationAt { get; private set; }

    public bool IsSuspended => SuspendedAt is not null;

    public static IntermediaryStanding For(SensitiveSoul intermediary)
    {
        ArgumentNullException.ThrowIfNull(intermediary);
        return new IntermediaryStanding { Intermediary = intermediary };
    }

    /// <summary>Progressive allowance, according to the donations of others already distributed.</summary>
    public static int ProgressiveAllowance(int distributed) => distributed switch
    {
        >= 20 => 30,
        >= 5 => 10,
        _ => 3,
    };

    public int AllowanceFor(int distributed) => CustomAllowance ?? ProgressiveAllowance(distributed);

    /// <summary>The first acceptance is kept.</summary>
    public void AcceptCharter(DateTimeOffset at) => CharterAcceptedAt ??= at;

    public void AuthorizeReservation(IntermediaryActivity activity, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(activity);

        if (IsSuspended)
            throw new DomainForbiddenException("intermediary.suspended", "This intermediary is suspended.");
        if (CharterAcceptedAt is null)
            throw new DomainException("intermediary.charter-required", "The charter must be accepted before reserving an offer.");
        if (activity.InHands >= AllowanceFor(activity.Distributed))
            throw new DomainException("intermediary.allowance-reached", "Tell what became of the offers already received before reserving another one.");

        LastReservationAt = now;
    }

    public void Suspend(SensitiveSoul admin, string reason, DateTimeOffset now)
    {
        EnsureNotSelf(admin);
        if (IsSuspended)
            throw new DomainException("intermediary.already-suspended", "This intermediary is already suspended.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("intermediary.suspension-reason-required", "A suspension must be explained.");
        if (reason.Trim().Length > ReasonMaxLength)
            throw new DomainException("intermediary.suspension-reason-too-long", $"The reason cannot exceed {ReasonMaxLength} characters.");

        SuspendedAt = now;
        SuspendedBy = admin;
        SuspensionReason = reason.Trim();
    }

    public void Reinstate(SensitiveSoul admin)
    {
        EnsureNotSelf(admin);
        if (!IsSuspended)
            throw new DomainException("intermediary.not-suspended", "This intermediary is not suspended.");

        SuspendedAt = null;
        SuspendedBy = null;
        SuspensionReason = null;
    }

    /// <summary>Grants a custom allowance, or goes back to the progressive one (<c>null</c>).</summary>
    public void SetCustomAllowance(SensitiveSoul admin, int? allowance)
    {
        EnsureNotSelf(admin);
        if (allowance is < 1 or > MaxCustomAllowance)
            throw new DomainException("intermediary.allowance-out-of-range", $"The allowance must be between 1 and {MaxCustomAllowance}.");

        CustomAllowance = allowance;
    }

    private void EnsureNotSelf(SensitiveSoul admin)
    {
        ArgumentNullException.ThrowIfNull(admin);
        if (Intermediary.Is(admin.Id))
            throw new DomainForbiddenException("intermediary.self-management", "You cannot manage your own standing.");
    }
}
