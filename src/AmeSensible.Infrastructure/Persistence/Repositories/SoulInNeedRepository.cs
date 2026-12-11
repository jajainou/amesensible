using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class SoulInNeedRepository(AmeSensibleDbContext context) : ISoulInNeedRepository
{
    private const int MaxResults = 500;

    public Task<SoulInNeed?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        context.SoulsInNeed.AsSplitQuery().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SoulInNeed>> GetActiveNearExactPositionAsync(GpsCoordinate position, double distanceInMeters, CancellationToken cancellationToken = default)
    {
        // Coarse filter in database with the bounding box, then exact distance in memory.
        var (minLat, maxLat, minLon, maxLon) = position.GetBoundingBox(distanceInMeters);

        var candidates = await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.Status == SoulInNeedStatus.Active
                        && s.ExactPosition.Latitude >= minLat && s.ExactPosition.Latitude <= maxLat
                        && s.ExactPosition.Longitude >= minLon && s.ExactPosition.Longitude <= maxLon)
            .Take(MaxResults)
            .ToListAsync(cancellationToken);

        return candidates.Where(s => s.ExactPosition.DistanceTo(position) <= distanceInMeters).ToList();
    }

    public async Task<IReadOnlyList<SoulInNeed>> GetActiveNearbyAsync(GpsCoordinate position, double distanceInMeters, CancellationToken cancellationToken = default)
    {
        var (minLat, maxLat, minLon, maxLon) = position.GetBoundingBox(distanceInMeters);

        var candidates = await context.SoulsInNeed
            .AsSplitQuery()
            .Where(s => s.Status == SoulInNeedStatus.Active
                        && s.PublicPosition.Latitude >= minLat && s.PublicPosition.Latitude <= maxLat
                        && s.PublicPosition.Longitude >= minLon && s.PublicPosition.Longitude <= maxLon)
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

    public Task<int> CountHelpedAsync(CancellationToken cancellationToken = default) =>
        context.SoulsInNeed.CountAsync(s => s.Needs.Any(n => n.Status == NeedStatus.Fulfilled), cancellationToken);

    public Task<int> CountFulfilledNeedsAsync(CancellationToken cancellationToken = default) =>
        context.Set<Need>().CountAsync(n => n.Status == NeedStatus.Fulfilled, cancellationToken);

    public void Add(SoulInNeed soulInNeed) => context.SoulsInNeed.Add(soulInNeed);
}
