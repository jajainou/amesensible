using AmeSensible.Domain.Entities;
using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// A donation (surplus, item, skill…) published by a Sensitive Soul.
/// <para>
/// Lifecycle: <c>Available</c> → (reserved by an INT) <c>Reserved</c> → (handed over) <c>InStock</c> at the INT
/// → either republished (<c>Available</c>, INT → INT) or <c>Distributed</c> to a Soul In Need.
/// The holder can also distribute it directly to a Soul In Need (AS → AB).
/// </para>
/// </summary>
public sealed class Offer : AggregateRoot
{
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 1000;

    private readonly List<OfferHandover> _handovers = [];

    // Required by EF Core
    private Offer()
    {
    }

    private Offer(SensitiveSoul donor, HelpCategory category, string title, string? description, GpsCoordinate pickupPosition, DateTimeOffset now)
    {
        Donor = donor;
        Holder = donor;
        Category = category;
        Title = title;
        Description = description;
        SetPickupPosition(pickupPosition);
        Status = OfferStatus.Available;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public HelpCategory Category { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }

    /// <summary>The AS who first gave the offer.</summary>
    public SensitiveSoul Donor { get; private set; } = null!;

    /// <summary>Who currently holds the offer (the donor, then the INT it was handed over to).</summary>
    public SensitiveSoul Holder { get; private set; } = null!;

    public SensitiveSoul? ReservedBy { get; private set; }
    public DateTimeOffset? ReservedAt { get; private set; }

    /// <summary>Where to pick the offer up. Only known while the offer is published or reserved.</summary>
    public GpsCoordinate? PickupPosition { get; private set; }

    public GpsCoordinate? PublicPosition { get; private set; }

    public OfferStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public long? DistributedToSoulInNeedId { get; private set; }
    public long? DistributedToNeedId { get; private set; }
    public DateTimeOffset? DistributedAt { get; private set; }

    public IReadOnlyCollection<OfferHandover> Handovers => _handovers.AsReadOnly();

    public static Offer Publish(SensitiveSoul donor, HelpCategory category, string title, string? description, GpsCoordinate pickupPosition, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(donor);
        ArgumentNullException.ThrowIfNull(pickupPosition);

        return new Offer(donor, category, NormalizeTitle(title), NormalizeDescription(description), pickupPosition, now);
    }

    /// <summary>An INT reserves the offer to collect it.</summary>
    public void Reserve(SensitiveSoul intermediary, DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Available, "offer.not-available", "Only an available offer can be reserved.");
        if (Holder.Is(intermediary.Id))
            throw new DomainException("offer.reserve-own", "You cannot reserve an offer you hold.");

        Status = OfferStatus.Reserved;
        ReservedBy = intermediary;
        ReservedAt = now;
        UpdatedAt = now;
    }

    /// <summary>The reservation is cancelled by the INT who made it or by the holder.</summary>
    public void CancelReservation(SensitiveSoul actor, DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Reserved, "offer.not-reserved", "This offer is not reserved.");
        if (!Holder.Is(actor.Id) && !ReservedBy!.Is(actor.Id))
            throw new DomainForbiddenException("offer.not-involved", "Only the holder or the one who reserved the offer can cancel the reservation.");

        Status = OfferStatus.Available;
        ReservedBy = null;
        ReservedAt = null;
        UpdatedAt = now;
    }

    /// <summary>The holder confirms the offer has been handed over to the INT who reserved it.</summary>
    public void HandOver(SensitiveSoul actor, DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Reserved, "offer.not-reserved", "This offer is not reserved.");
        EnsureHolder(actor);

        _handovers.Add(new OfferHandover(Holder, ReservedBy!, now));
        Holder = ReservedBy!;
        ReservedBy = null;
        ReservedAt = null;
        PickupPosition = null;
        PublicPosition = null;
        Status = OfferStatus.InStock;
        UpdatedAt = now;
    }

    /// <summary>An INT publishes again an offer it holds, so that another INT can collect it (INT → INT).</summary>
    public void Republish(SensitiveSoul actor, GpsCoordinate pickupPosition, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(pickupPosition);
        EnsureStatus(OfferStatus.InStock, "offer.not-in-stock", "Only an offer in stock can be published again.");
        EnsureHolder(actor);

        SetPickupPosition(pickupPosition);
        Status = OfferStatus.Available;
        UpdatedAt = now;
    }

    /// <summary>
    /// Marks the offer as given to a Soul In Need. Use <see cref="Services.HelpDistribution"/>
    /// to keep the Soul In Need's need consistent.
    /// </summary>
    internal void MarkDistributed(SensitiveSoul actor, long soulInNeedId, long needId, DateTimeOffset now)
    {
        if (Status is not (OfferStatus.Available or OfferStatus.InStock))
            throw new DomainException("offer.not-distributable", "Only an available or in-stock offer can be distributed.");
        EnsureHolder(actor);

        Status = OfferStatus.Distributed;
        DistributedToSoulInNeedId = soulInNeedId;
        DistributedToNeedId = needId;
        DistributedAt = now;
        PickupPosition = null;
        PublicPosition = null;
        UpdatedAt = now;
    }

    public void Withdraw(SensitiveSoul actor, DateTimeOffset now)
    {
        if (Status is not (OfferStatus.Available or OfferStatus.InStock))
            throw new DomainException("offer.not-withdrawable", "Only an available or in-stock offer can be withdrawn.");
        EnsureHolder(actor);

        Status = OfferStatus.Withdrawn;
        PickupPosition = null;
        PublicPosition = null;
        UpdatedAt = now;
    }

    public bool IsInvolved(string userId) =>
        Donor.Is(userId) || Holder.Is(userId) || (ReservedBy?.Is(userId) ?? false)
        || _handovers.Any(h => h.From.Is(userId) || h.To.Is(userId));

    /// <summary>The exact pickup position is only shared with the holder and the INT who reserved the offer.</summary>
    public bool CanSeeExactPosition(string userId) =>
        PickupPosition is not null && (Holder.Is(userId) || (Status == OfferStatus.Reserved && ReservedBy!.Is(userId)));

    private void SetPickupPosition(GpsCoordinate position)
    {
        PickupPosition = position;
        PublicPosition = position.Blur();
    }

    private void EnsureHolder(SensitiveSoul actor)
    {
        if (!Holder.Is(actor.Id))
            throw new DomainForbiddenException("offer.not-holder", "Only the holder of the offer can do this.");
    }

    private void EnsureStatus(OfferStatus expected, string code, string message)
    {
        if (Status != expected)
            throw new DomainException(code, message);
    }

    private static string NormalizeTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("offer.title-required", "An offer must have a title.");

        var trimmed = title.Trim();
        if (trimmed.Length > TitleMaxLength)
            throw new DomainException("offer.title-too-long", $"The title cannot exceed {TitleMaxLength} characters.");
        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > DescriptionMaxLength)
            throw new DomainException("offer.description-too-long", $"The description cannot exceed {DescriptionMaxLength} characters.");
        return trimmed;
    }
}
