using System.Globalization;
using System.Security.Cryptography;
using AmeSensible.Domain.Entities;
using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// A donation (surplus, item, skill…) published by a Sensitive Soul.
/// <para>
/// Lifecycle: <c>Available</c> → (reserved by an INT) <c>Reserved</c> → (handed over) <c>InStock</c> at the INT
/// → either republished (<c>Available</c>, INT → INT), <c>Distributed</c> (to a Soul In Need or through a PDD)
/// or <c>Lost</c>. An INT must always tell what became of an offer it received: only the donor can withdraw it.
/// The holder can also distribute it directly to a Soul In Need (AS → AB).
/// </para>
/// </summary>
public sealed class Offer : AggregateRoot
{
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 1000;
    public const int LossNoteMaxLength = 500;
    public const int HandoverCodeLength = 6;

    /// <summary>A reservation not followed by a handover within this period is released.</summary>
    public static readonly TimeSpan ReservationDuration = TimeSpan.FromHours(72);

    /// <summary>Time given to an INT to tell what became of an offer it received, before being reminded.</summary>
    public static readonly TimeSpan FoodDistributionDelay = TimeSpan.FromDays(7);
    public static readonly TimeSpan DistributionDelay = TimeSpan.FromDays(30);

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
    public DateTimeOffset? ReservedUntil => ReservedAt + ReservationDuration;

    /// <summary>
    /// Only shown to the INT who reserved the offer, who gives it to the holder when receiving the offer: both sides
    /// thus confirm the handover, without asking anything to the Souls In Need.
    /// </summary>
    public string? HandoverCode { get; private set; }

    /// <summary>When the current holder received the offer. <c>null</c> while the donor holds it.</summary>
    public DateTimeOffset? ReceivedAt { get; private set; }

    /// <summary>When the INT who holds the offer is reminded to tell what became of it.</summary>
    public DateTimeOffset? NewsExpectedAt =>
        Status is OfferStatus.Available or OfferStatus.Reserved or OfferStatus.InStock
            ? ReceivedAt + DistributionDelayOf(Category)
            : null;

    /// <summary>Where to pick the offer up. Only known while the offer is published or reserved.</summary>
    public GpsCoordinate? PickupPosition { get; private set; }

    public GpsCoordinate? PublicPosition { get; private set; }

    public OfferStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public long? DistributedToSoulInNeedId { get; private set; }
    public long? DistributedToNeedId { get; private set; }
    public long? DistributedAtPointId { get; private set; }
    public DateTimeOffset? DistributedAt { get; private set; }

    public OfferLossReason? LossReason { get; private set; }
    public string? LossNote { get; private set; }

    /// <summary>The offer has been received from someone else by its current holder.</summary>
    public bool HasBeenHandedOver => _handovers.Count > 0;

    public IReadOnlyCollection<OfferHandover> Handovers => _handovers.AsReadOnly();

    public static Offer Publish(SensitiveSoul donor, HelpCategory category, string title, string? description, GpsCoordinate pickupPosition, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(donor);
        ArgumentNullException.ThrowIfNull(pickupPosition);
        EnsureCanBeDonated(category);

        return new Offer(donor, category, NormalizeTitle(title), NormalizeDescription(description), pickupPosition, now);
    }

    /// <summary>An INT reserves the offer to collect it.</summary>
    public void Reserve(SensitiveSoul intermediary, DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Available, "offer.not-available", "Only an available offer can be reserved.");
        EnsureCanBeDonated(Category);
        if (Holder.Is(intermediary.Id))
            throw new DomainException("offer.reserve-own", "You cannot reserve an offer you hold.");

        Status = OfferStatus.Reserved;
        ReservedBy = intermediary;
        ReservedAt = now;
        HandoverCode = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        UpdatedAt = now;
    }

    /// <summary>The reservation is cancelled by the INT who made it or by the holder.</summary>
    public void CancelReservation(SensitiveSoul actor, DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Reserved, "offer.not-reserved", "This offer is not reserved.");
        if (!Holder.Is(actor.Id) && !ReservedBy!.Is(actor.Id))
            throw new DomainForbiddenException("offer.not-involved", "Only the holder or the one who reserved the offer can cancel the reservation.");

        ReleaseReservation(now);
    }

    /// <summary>The INT did not collect the offer in time: someone else can reserve it.</summary>
    public void ReleaseOverdueReservation(DateTimeOffset now)
    {
        if (Status != OfferStatus.Reserved || now < ReservedUntil)
            throw new DomainException("offer.reservation-not-overdue", "Only an overdue reservation can be released automatically.");

        ReleaseReservation(now);
    }

    /// <summary>The offer is available again, e.g. because the INT who reserved it has been suspended.</summary>
    public void ReleaseReservation(DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Reserved, "offer.not-reserved", "This offer is not reserved.");

        Status = OfferStatus.Available;
        ReservedBy = null;
        ReservedAt = null;
        HandoverCode = null;
        UpdatedAt = now;
    }

    /// <summary>The holder confirms the handover with the code given by the INT who reserved the offer.</summary>
    public void HandOver(SensitiveSoul actor, string code, DateTimeOffset now)
    {
        EnsureStatus(OfferStatus.Reserved, "offer.not-reserved", "This offer is not reserved.");
        EnsureHolder(actor);
        if (string.Concat((code ?? "").Where(c => !char.IsWhiteSpace(c))) != HandoverCode)
            throw new DomainException("offer.handover-code-invalid", "The handover code is wrong.");

        _handovers.Add(new OfferHandover(Holder, ReservedBy!, now));
        Holder = ReservedBy!;
        ReceivedAt = now;
        ReservedBy = null;
        ReservedAt = null;
        HandoverCode = null;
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
        EnsureCanBeDonated(Category);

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
        EndAsDistributed(actor, now);
        DistributedToSoulInNeedId = soulInNeedId;
        DistributedToNeedId = needId;
    }

    /// <summary>
    /// Marks the offer as given to Souls In Need who came to a PDD. Use <see cref="Services.HelpDistribution"/>
    /// to check the distribution point.
    /// </summary>
    internal void MarkDistributedAtPoint(SensitiveSoul actor, long distributionPointId, DateTimeOffset now)
    {
        EndAsDistributed(actor, now);
        DistributedAtPointId = distributionPointId;
    }

    private void EndAsDistributed(SensitiveSoul actor, DateTimeOffset now)
    {
        if (Status is not (OfferStatus.Available or OfferStatus.InStock))
            throw new DomainException("offer.not-distributable", "Only an available or in-stock offer can be distributed.");
        EnsureHolder(actor);

        Status = OfferStatus.Distributed;
        DistributedAt = now;
        PickupPosition = null;
        PublicPosition = null;
        UpdatedAt = now;
    }

    /// <summary>The INT who received the offer explains why it could not be distributed.</summary>
    public void DeclareLost(SensitiveSoul actor, OfferLossReason reason, string? note, DateTimeOffset now)
    {
        EnsureHolder(actor);
        if (!HasBeenHandedOver)
            throw new DomainException("offer.not-received", "Only an offer received from someone else can be declared lost.");
        if (Status is not (OfferStatus.Available or OfferStatus.InStock))
            throw new DomainException("offer.not-in-stock", "Only an available or in-stock offer can be declared lost.");

        var trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (reason == OfferLossReason.Other && trimmed is null)
            throw new DomainException("offer.loss-note-required", "Explain what happened to the offer.");
        if (trimmed?.Length > LossNoteMaxLength)
            throw new DomainException("offer.loss-note-too-long", $"The note cannot exceed {LossNoteMaxLength} characters.");

        Status = OfferStatus.Lost;
        LossReason = reason;
        LossNote = trimmed;
        PickupPosition = null;
        PublicPosition = null;
        UpdatedAt = now;
    }

    /// <summary>The donor changes its mind. An INT cannot make an offer it received disappear this way.</summary>
    public void Withdraw(SensitiveSoul actor, DateTimeOffset now)
    {
        if (Status is not (OfferStatus.Available or OfferStatus.InStock))
            throw new DomainException("offer.not-withdrawable", "Only an available or in-stock offer can be withdrawn.");
        EnsureHolder(actor);
        if (HasBeenHandedOver)
            throw new DomainException("offer.withdraw-received", "An offer received from someone else cannot be withdrawn: tell what became of it.");

        Status = OfferStatus.Withdrawn;
        PickupPosition = null;
        PublicPosition = null;
        UpdatedAt = now;
    }

    /// <summary>
    /// Whom the user deals with on this offer: its holder, or else the INT who reserved it, or else who handed it over.
    /// </summary>
    public SensitiveSoul? CounterpartOf(string userId) =>
        !Holder.Is(userId)
            ? Holder
            : ReservedBy ?? _handovers.OrderByDescending(h => h.At).FirstOrDefault(h => h.To.Is(userId))?.From;

    public static TimeSpan DistributionDelayOf(HelpCategory category) =>
        category == HelpCategory.Food ? FoodDistributionDelay : DistributionDelay;

    /// <summary>After twice the delay given to the INT, the administrators are warned too.</summary>
    public static bool IsDormantAt(DateTimeOffset now, HelpCategory category, DateTimeOffset receivedAt) =>
        now >= receivedAt + 2 * DistributionDelayOf(category);

    public bool IsInvolved(string userId) =>
        Donor.Is(userId) || Holder.Is(userId) || (ReservedBy?.Is(userId) ?? false)
        || _handovers.Any(h => h.From.Is(userId) || h.To.Is(userId));

    /// <summary>The offers that are not public any more are only visible to the people involved.</summary>
    public bool IsVisibleTo(string userId) =>
        Status is OfferStatus.Available or OfferStatus.Reserved || IsInvolved(userId);

    /// <summary>The exact pickup position is only shared with the holder and the INT who reserved the offer.</summary>
    public bool CanSeeExactPosition(string userId) =>
        PickupPosition is not null && (Holder.Is(userId) || (Status == OfferStatus.Reserved && ReservedBy!.Is(userId)));

    private void SetPickupPosition(GpsCoordinate position)
    {
        PickupPosition = position;
        PublicPosition = position.Blur();
    }

    /// <summary>
    /// Medicines do not change hands between members: health risk and trafficking. A need of medicine can still be
    /// reported, and the PDD of the health sector can distribute them.
    /// </summary>
    public static bool CanBeDonated(HelpCategory category) => category != HelpCategory.Medicine;

    private static void EnsureCanBeDonated(HelpCategory category)
    {
        if (!CanBeDonated(category))
            throw new DomainException("offer.medicine-refused", "Medicines cannot be donated: bring them back to a pharmacy.");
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
