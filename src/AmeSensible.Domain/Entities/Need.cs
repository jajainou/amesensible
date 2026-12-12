using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Entities;

/// <summary>
/// A need of a Soul In Need (food, clothing, skill…). Part of the <c>SoulInNeed</c> aggregate:
/// it must only be modified through its aggregate root.
/// </summary>
public sealed class Need : Entity
{
    public const int DescriptionMaxLength = 500;

    /// <summary>
    /// Taking charge of a need is a commitment limited in time: past this duration without the need being fulfilled,
    /// it is released automatically so that someone else can help (the helper can extend it by taking charge again).
    /// </summary>
    public static readonly TimeSpan TakeChargeDuration = TimeSpan.FromHours(72);

    /// <summary>
    /// Number of needs a Sensitive Soul can take charge of at the same time: taking charge discloses the exact position
    /// of the Soul In Need, so nobody can collect the positions of everyone.
    /// </summary>
    public const int MaxTakenChargePerHelper = 5;

    // Required by EF Core
    private Need()
    {
    }

    internal Need(HelpCategory category, string? description, bool isUrgent, DateTimeOffset now)
    {
        Category = category;
        Description = NormalizeDescription(description);
        IsUrgent = isUrgent;
        Status = NeedStatus.Open;
        CreatedAt = now;
    }

    public HelpCategory Category { get; private set; }
    public string? Description { get; private set; }

    /// <summary>Urgent needs (cold night, medicine…) are shown first to the helpers.</summary>
    public bool IsUrgent { get; private set; }

    public NeedStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public SensitiveSoul? TakenChargeBy { get; private set; }
    public DateTimeOffset? TakenChargeAt { get; private set; }

    public SensitiveSoul? FulfilledBy { get; private set; }
    public DateTimeOffset? FulfilledAt { get; private set; }

    /// <summary>Offer used to fulfil this need, if any (scenarios AS → INT → AB and INT → INT → AB).</summary>
    public long? FulfilledWithOfferId { get; private set; }

    public bool IsPending => Status is NeedStatus.Open or NeedStatus.TakenCharge;

    /// <summary>End of the commitment of the helper, when the need is taken charge of.</summary>
    public DateTimeOffset? TakenChargeUntil =>
        Status == NeedStatus.TakenCharge ? TakenChargeAt + TakeChargeDuration : null;

    public bool IsTakeChargeOverdueAt(DateTimeOffset now) => now >= TakenChargeUntil;

    internal void TakeCharge(SensitiveSoul helper, DateTimeOffset now)
    {
        if (Status == NeedStatus.TakenCharge && TakenChargeBy!.Is(helper.Id))
        {
            // Taking charge again extends the commitment.
            TakenChargeAt = now;
            return;
        }

        if (Status != NeedStatus.Open)
            throw new DomainException("need.not-open", "Only an open need can be taken charge of.");

        Status = NeedStatus.TakenCharge;
        TakenChargeBy = helper;
        TakenChargeAt = now;
    }

    internal void Release(SensitiveSoul helper)
    {
        if (Status != NeedStatus.TakenCharge)
            throw new DomainException("need.not-taken-charge", "This need is not taken charge of.");
        if (!TakenChargeBy!.Is(helper.Id))
            throw new DomainForbiddenException("need.not-taker", "Only the one who took charge of the need can release it.");

        Reopen();
    }

    /// <summary>The helper did not fulfil the need in time: it is open again.</summary>
    internal void ReleaseOverdue(DateTimeOffset now)
    {
        if (!IsTakeChargeOverdueAt(now))
            throw new DomainException("need.not-overdue", "Only an overdue taking charge can be released automatically.");

        Reopen();
    }

    private void Reopen()
    {
        Status = NeedStatus.Open;
        TakenChargeBy = null;
        TakenChargeAt = null;
    }

    internal void Fulfil(SensitiveSoul helper, DateTimeOffset now, long? offerId)
    {
        if (!IsPending)
            throw new DomainException("need.not-pending", "This need is already fulfilled or cancelled.");
        if (Status == NeedStatus.TakenCharge && !TakenChargeBy!.Is(helper.Id))
            throw new DomainForbiddenException("need.taken-by-someone-else", "This need is taken charge of by someone else.");

        if (Status == NeedStatus.Open)
        {
            // Only giving an offer fulfils an open need directly: otherwise anybody could make the needs disappear.
            if (offerId is null)
                throw new DomainException("need.not-taken-charge", "A need must be taken charge of before being fulfilled.");

            TakenChargeBy = helper;
            TakenChargeAt = now;
        }

        Status = NeedStatus.Fulfilled;
        FulfilledBy = helper;
        FulfilledAt = now;
        FulfilledWithOfferId = offerId;
    }

    internal void Cancel()
    {
        if (!IsPending)
            throw new DomainException("need.not-pending", "This need is already fulfilled or cancelled.");

        Status = NeedStatus.Cancelled;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > DescriptionMaxLength)
            throw new DomainException("need.description-too-long", $"The description cannot exceed {DescriptionMaxLength} characters.");
        return trimmed;
    }
}
