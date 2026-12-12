using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.RepositoryInterfaces;

/// <summary>
/// Repository of the <see cref="DistributionPoint"/> aggregate root.
/// </summary>
public interface IDistributionPointRepository
{
    Task<DistributionPoint?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DistributionPoint>> GetActiveNearbyAsync(GpsCoordinate position, double distanceInMeters, HelpCategory? category, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DistributionPoint>> GetManagedByAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>The identifiers of the open distribution points, the most recent first.</summary>
    Task<IReadOnlyList<long>> GetActiveIdsAsync(int maxResults, CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    void Add(DistributionPoint distributionPoint);
}
