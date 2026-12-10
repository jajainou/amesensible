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

    // Required by EF Core
    private Need()
    {
    }

    internal Need(HelpCategory category, string? description, DateTimeOffset now)
    {
        Category = category;
        Description = NormalizeDescription(description);
        Status = NeedStatus.Open;
        CreatedAt = now;
    }

    public HelpCategory Category { get; private set; }
    public string? Description { get; private set; }
    public NeedStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public SensitiveSoul? TakenChargeBy { get; private set; }
    public DateTimeOffset? TakenChargeAt { get; private set; }

    public SensitiveSoul? FulfilledBy { get; private set; }
    public DateTimeOffset? FulfilledAt { get; private set; }

    /// <summary>Offer used to fulfil this need, if any (scenarios AS → INT → AB and INT → INT → AB).</summary>
    public long? FulfilledWithOfferId { get; private set; }

    public bool IsPending => Status is NeedStatus.Open or NeedStatus.TakenCharge;

    internal void TakeCharge(SensitiveSoul helper, DateTimeOffset now)
    {
        if (Status == NeedStatus.TakenCharge && TakenChargeBy!.Is(helper.Id))
            return; // idempotent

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
