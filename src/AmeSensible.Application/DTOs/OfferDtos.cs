using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

public sealed record OfferDto(
    long Id,
    HelpCategory Category,
    string Title,
    string? Description,
    OfferStatus Status,
    double? Latitude,
    double? Longitude,
    bool IsExactPosition,
    string DonorName,
    bool DonatedByMe,
    string HolderName,
    bool HeldByMe,
    string? ReservedByName,
    bool ReservedByMe,
    DateTimeOffset? ReservedUntil,
    string? HandoverCode,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? NewsExpectedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    double? DistanceInMeters,
    long? DistributedToSoulInNeedId,
    long? DistributedAtPointId,
    DateTimeOffset? DistributedAt,
    OfferLossReason? LossReason,
    string? LossNote,
    IReadOnlyList<OfferHandoverDto> Handovers)
{
    public static OfferDto From(Offer offer, string? viewerId, GpsCoordinate? origin = null, bool isAdmin = false)
    {
        var exact = viewerId is not null && offer.CanSeeExactPosition(viewerId);
        var position = exact ? offer.PickupPosition : offer.PublicPosition;
        // An administrator needs the whole journey of the offer to examine an abuse report.
        var involved = isAdmin || (viewerId is not null && offer.IsInvolved(viewerId));

        return new OfferDto(
            offer.Id,
            offer.Category,
            offer.Title,
            offer.Description,
            offer.Status,
            position?.Latitude,
            position?.Longitude,
            exact,
            offer.Donor.DisplayName,
            viewerId is not null && offer.Donor.Is(viewerId),
            offer.Holder.DisplayName,
            viewerId is not null && offer.Holder.Is(viewerId),
            offer.ReservedBy?.DisplayName,
            viewerId is not null && (offer.ReservedBy?.Is(viewerId) ?? false),
            offer.ReservedUntil,
            // Not even for the holder or the administrators: it proves that the intermediary received the offer.
            viewerId is not null && (offer.ReservedBy?.Is(viewerId) ?? false) ? offer.HandoverCode : null,
            involved ? offer.ReceivedAt : null,
            involved ? offer.NewsExpectedAt : null,
            offer.CreatedAt,
            offer.UpdatedAt,
            origin is null || offer.PublicPosition is null ? null : Math.Round(origin.DistanceTo(offer.PublicPosition)),
            // The donor knows that its offer has been distributed, not to whom.
            isAdmin || (viewerId is not null && offer.Holder.Is(viewerId)) ? offer.DistributedToSoulInNeedId : null,
            involved ? offer.DistributedAtPointId : null,
            offer.DistributedAt,
            involved ? offer.LossReason : null,
            involved ? offer.LossNote : null,
            // The chain of handovers is only disclosed to those who took part in it and to the administrators.
            involved
                ? offer.Handovers.OrderBy(h => h.At).Select(h => new OfferHandoverDto(h.From.DisplayName, h.To.DisplayName, h.At)).ToArray()
                : []);
    }
}

public sealed record OfferHandoverDto(string From, string To, DateTimeOffset At);
