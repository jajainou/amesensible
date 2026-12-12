using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Services;

/// <summary>
/// Domain service: an offer is given to a Soul In Need to fulfil one of its needs.
/// Both aggregates are updated and must be persisted in the same unit of work.
/// </summary>
public static class HelpDistribution
{
    public static void Distribute(Offer offer, SoulInNeed soulInNeed, long needId, SensitiveSoul helper, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(soulInNeed);

        var need = soulInNeed.GetNeed(needId);
        if (need.Category != offer.Category)
            throw new DomainException("distribution.category-mismatch", "The offer does not match the category of the need.");

        // If any rule is violated an exception is thrown before the unit of work is committed,
        // so neither aggregate is persisted half-modified.
        offer.MarkDistributed(helper, soulInNeed.Id, needId, now);
        soulInNeed.FulfilNeed(needId, helper, now, offer.Id);
    }

    /// <summary>
    /// The offer is given through a PDD to people who are not followed individually. The point must be managed by
    /// the holder, who thus answers for it; to supply the point of another INT, the offer is handed over to it.
    /// </summary>
    public static void DistributeAtPoint(Offer offer, DistributionPoint point, SensitiveSoul helper, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(point);

        if (!point.IsManagedBy(helper.Id))
            throw new DomainForbiddenException("distribution-point.not-manager", "Only the manager of the distribution point can do this.");
        if (!point.IsActive)
            throw new DomainException("distribution.point-closed", "The distribution point is closed.");
        if (!point.Categories.Contains(offer.Category))
            throw new DomainException("distribution.point-category-mismatch", "The distribution point does not distribute this category of help.");

        offer.MarkDistributedAtPoint(helper, point.Id, now);
    }
}
