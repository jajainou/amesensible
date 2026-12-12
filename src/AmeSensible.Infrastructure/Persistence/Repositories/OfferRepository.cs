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
            .Where(o => o.Status == OfferStatus.Available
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

    public Task<int> CountDistributedAsync(CancellationToken cancellationToken = default) =>
        context.Offers.CountAsync(o => o.Status == OfferStatus.Distributed, cancellationToken);

    public void Add(Offer offer) => context.Offers.Add(offer);
}
