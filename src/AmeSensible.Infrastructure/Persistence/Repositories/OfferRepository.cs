using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class OfferRepository(AmeSensibleDbContext context) : IOfferRepository
{
    private const int MaxResults = 500;

    public Task<Offer?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        context.Offers.AsSplitQuery().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Offer>> GetAvailableNearbyAsync(GpsCoordinate position, double distanceInMeters, HelpCategory? category, CancellationToken cancellationToken = default)
    {
        var (minLat, maxLat, minLon, maxLon) = position.GetBoundingBox(distanceInMeters);
        // The closest first, so that distant (or fake) entries never push the closest ones out of the results.
        var (latitude, longitude) = (position.Latitude, position.Longitude);
        var longitudeScale = Math.Pow(Math.Cos(latitude * Math.PI / 180), 2);

        var query = context.Offers
            .AsSplitQuery()
            // The medicines published before they were refused are not offered any more.
            .Where(o => o.Status == OfferStatus.Available && o.Category != HelpCategory.Medicine
                        && o.PublicPosition!.Latitude >= minLat && o.PublicPosition.Latitude <= maxLat
                        && o.PublicPosition.Longitude >= minLon && o.PublicPosition.Longitude <= maxLon);
        if (category is not null)
            query = query.Where(o => o.Category == category);

        var candidates = await query
            .OrderBy(o => (o.PublicPosition!.Latitude - latitude) * (o.PublicPosition!.Latitude - latitude)
                          + (o.PublicPosition!.Longitude - longitude) * (o.PublicPosition!.Longitude - longitude) * longitudeScale)
            .ThenBy(o => o.Id)
            .Take(MaxResults).ToListAsync(cancellationToken);
        return candidates.Where(o => o.PublicPosition!.DistanceTo(position) <= distanceInMeters).ToList();
    }

    public async Task<IReadOnlyList<Offer>> GetInvolvingAsync(string userId, CancellationToken cancellationToken = default) =>
        await context.Offers
            .AsSplitQuery()
            .Where(o => o.Donor.Id == userId
                        || o.Holder.Id == userId
                        || o.ReservedBy!.Id == userId
                        || o.Handovers.Any(h => h.From.Id == userId || h.To.Id == userId))
            .OrderByDescending(o => o.UpdatedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Offer>> GetReservedSinceAsync(DateTimeOffset threshold, int maxCount, CancellationToken cancellationToken = default) =>
        await context.Offers
            .AsSplitQuery()
            .Where(o => o.Status == OfferStatus.Reserved && o.ReservedAt <= threshold)
            .OrderBy(o => o.ReservedAt).ThenBy(o => o.Id)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Offer>> GetReservedByAsync(string userId, CancellationToken cancellationToken = default) =>
        await context.Offers
            .AsSplitQuery()
            .Where(o => o.Status == OfferStatus.Reserved && o.ReservedBy!.Id == userId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, IntermediaryActivity>> GetActivityAsync(IReadOnlyCollection<string> userIds, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var received = await context.Offers
            .Where(o => userIds.Contains(o.Holder.Id) && o.Donor.Id != o.Holder.Id)
            .GroupBy(o => new { UserId = o.Holder.Id, o.Status })
            .Select(g => new { g.Key.UserId, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var reserved = await context.Offers
            .Where(o => o.Status == OfferStatus.Reserved && userIds.Contains(o.ReservedBy!.Id))
            .GroupBy(o => o.ReservedBy!.Id)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.UserId, g => g.Count, cancellationToken);

        var waiting = await context.Offers
            .Where(o => userIds.Contains(o.Holder.Id) && o.Donor.Id != o.Holder.Id && o.ReceivedAt != null
                        && (o.Status == OfferStatus.InStock || o.Status == OfferStatus.Available || o.Status == OfferStatus.Reserved))
            .Select(o => new { UserId = o.Holder.Id, o.Category, ReceivedAt = o.ReceivedAt!.Value })
            .ToListAsync(cancellationToken);
        var toSelfReported = await context.Offers
            .Where(o => userIds.Contains(o.Holder.Id) && o.Donor.Id != o.Holder.Id && o.Status == OfferStatus.Distributed
                        && context.SoulsInNeed.Any(s => s.Id == o.DistributedToSoulInNeedId && s.ReportedBy.Id == o.Holder.Id))
            .GroupBy(o => o.Holder.Id)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.UserId, g => g.Count, cancellationToken);

        return received.Select(r => r.UserId).Concat(reserved.Keys).Distinct().ToDictionary(
            id => id,
            id =>
            {
                var mine = received.Where(r => r.UserId == id).ToArray();
                return new IntermediaryActivity(
                    reserved.GetValueOrDefault(id)
                    + mine.Where(r => r.Status is OfferStatus.InStock or OfferStatus.Available or OfferStatus.Reserved).Sum(r => r.Count),
                    mine.Where(r => r.Status == OfferStatus.Distributed).Sum(r => r.Count),
                    mine.Where(r => r.Status == OfferStatus.Lost).Sum(r => r.Count),
                    waiting.Count(w => w.UserId == id && Offer.IsDormantAt(now, w.Category, w.ReceivedAt)),
                    toSelfReported.GetValueOrDefault(id));
            });
    }

    public Task<int> CountDistributedAsync(CancellationToken cancellationToken = default) =>
        context.Offers.CountAsync(o => o.Status == OfferStatus.Distributed, cancellationToken);

    public void Add(Offer offer) => context.Offers.Add(offer);
}
