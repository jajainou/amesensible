using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class DistributionPointRepository(AmeSensibleDbContext context) : IDistributionPointRepository
{
    private const int MaxResults = 500;

    public Task<DistributionPoint?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        context.DistributionPoints.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<DistributionPoint>> GetActiveNearbyAsync(GpsCoordinate position, double distanceInMeters, HelpCategory? category, CancellationToken cancellationToken = default)
    {
        var (minLat, maxLat, minLon, maxLon) = position.GetBoundingBox(distanceInMeters);

        var candidates = await context.DistributionPoints
            .Where(p => p.IsActive
                        && p.Position.Latitude >= minLat && p.Position.Latitude <= maxLat
                        && p.Position.Longitude >= minLon && p.Position.Longitude <= maxLon)
            .Take(MaxResults)
            .ToListAsync(cancellationToken);

        // The category filter on the primitive collection is applied in memory (portable across providers).
        return candidates
            .Where(p => p.Position.DistanceTo(position) <= distanceInMeters)
            .Where(p => category is null || p.Categories.Contains(category.Value))
            .ToList();
    }

    public async Task<IReadOnlyList<DistributionPoint>> GetManagedByAsync(string userId, CancellationToken cancellationToken = default) =>
        await context.DistributionPoints
            .Where(p => p.Manager.Id == userId)
            .ToListAsync(cancellationToken);

    public Task<int> CountActiveAsync(CancellationToken cancellationToken = default) =>
        context.DistributionPoints.CountAsync(p => p.IsActive, cancellationToken);

    public void Add(DistributionPoint distributionPoint) => context.DistributionPoints.Add(distributionPoint);
}
