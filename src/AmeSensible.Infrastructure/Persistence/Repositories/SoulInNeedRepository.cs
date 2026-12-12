using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class SoulInNeedRepository(AmeSensibleDbContext context) : ISoulInNeedRepository
{
    private const int MaxResults = 500;
    private const int MaxPossibleDuplicates = 20;

    public Task<SoulInNeed?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        context.SoulsInNeed.AsSplitQuery().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SoulInNeed>> GetPossibleDuplicatesAsync(GpsCoordinate position, double distanceInMeters, CancellationToken cancellationToken = default)
    {
        // Every cell of the blurring grid touched by the search area (with a margin for the floating point errors).
        const double margin = 1e-7;
        var box = position.GetBoundingBox(distanceInMeters);
        var min = new GpsCoordinate(box.MinLat, box.MinLon).Blur();
        var max = new GpsCoordinate(box.MaxLat, box.MaxLon).Blur();
        var (minLat, maxLat) = (min.Latitude - margin, max.Latitude + margin);
        var (minLon, maxLon) = (min.Longitude - margin, max.Longitude + margin);

        var candidates = await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.Status == SoulInNeedStatus.Active
                        && s.PublicPosition.Latitude >= minLat && s.PublicPosition.Latitude <= maxLat
                        && s.PublicPosition.Longitude >= minLon && s.PublicPosition.Longitude <= maxLon)
            .OrderByDescending(s => s.LastActivityAt).ThenBy(s => s.Id)
            .Take(MaxPossibleDuplicates)
            .ToListAsync(cancellationToken);

        return candidates.OrderBy(s => s.PublicPosition.DistanceTo(position)).ToList();
    }

    public async Task<IReadOnlyList<SoulInNeed>> GetActiveNearbyAsync(GpsCoordinate position, double distanceInMeters, CancellationToken cancellationToken = default)
    {
        var (minLat, maxLat, minLon, maxLon) = position.GetBoundingBox(distanceInMeters);
        // The closest first, so that distant (or fake) entries never push the closest ones out of the results.
        var (latitude, longitude) = (position.Latitude, position.Longitude);
        var longitudeScale = Math.Pow(Math.Cos(latitude * Math.PI / 180), 2);

        var candidates = await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.Status == SoulInNeedStatus.Active
                        && s.PublicPosition.Latitude >= minLat && s.PublicPosition.Latitude <= maxLat
                        && s.PublicPosition.Longitude >= minLon && s.PublicPosition.Longitude <= maxLon)
            .OrderBy(s => (s.PublicPosition.Latitude - latitude) * (s.PublicPosition.Latitude - latitude)
                          + (s.PublicPosition.Longitude - longitude) * (s.PublicPosition.Longitude - longitude) * longitudeScale)
            .ThenBy(s => s.Id)
            .Take(MaxResults)
            .ToListAsync(cancellationToken);

        return candidates.Where(s => s.PublicPosition.DistanceTo(position) <= distanceInMeters).ToList();
    }

    public async Task<IReadOnlyList<SoulInNeed>> GetInvolvingAsync(string userId, CancellationToken cancellationToken = default) =>
        await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.ReportedBy.Id == userId || s.Needs.Any(n => n.TakenChargeBy!.Id == userId))
            .OrderByDescending(s => s.LastActivityAt)
            .Take(100)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SoulInNeed>> GetActiveWithoutActivitySinceAsync(DateTimeOffset threshold, int maxCount, CancellationToken cancellationToken = default) =>
        await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.Status == SoulInNeedStatus.Active && s.LastActivityAt <= threshold)
            .OrderBy(s => s.LastActivityAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SoulInNeed>> GetActiveWithNeedTakenChargeSinceAsync(DateTimeOffset threshold, int maxCount, CancellationToken cancellationToken = default) =>
        await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.Status == SoulInNeedStatus.Active
                        && s.Needs.Any(n => n.Status == NeedStatus.TakenCharge && n.TakenChargeAt <= threshold))
            .OrderBy(s => s.Id)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public Task<int> CountNeedsTakenChargeByAsync(string userId, CancellationToken cancellationToken = default) =>
        context.SoulsInNeed
            .Where(s => s.Status == SoulInNeedStatus.Active)
            .SelectMany(s => s.Needs)
            .CountAsync(n => n.Status == NeedStatus.TakenCharge && n.TakenChargeBy!.Id == userId, cancellationToken);

    public Task<int> CountHelpedAsync(CancellationToken cancellationToken = default) =>
        context.SoulsInNeed.CountAsync(s => s.Needs.Any(n => n.Status == NeedStatus.Fulfilled), cancellationToken);

    public Task<int> CountFulfilledNeedsAsync(CancellationToken cancellationToken = default) =>
        context.Set<Need>().CountAsync(n => n.Status == NeedStatus.Fulfilled, cancellationToken);

    public void Add(SoulInNeed soulInNeed) => context.SoulsInNeed.Add(soulInNeed);
}
