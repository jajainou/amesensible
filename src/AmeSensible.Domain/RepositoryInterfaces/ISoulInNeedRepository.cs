using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.RepositoryInterfaces;

/// <summary>
/// Repository of the <see cref="SoulInNeed"/> aggregate root.
/// Queries are encapsulated: no IQueryable is exposed.
/// </summary>
public interface ISoulInNeedRepository
{
    Task<SoulInNeed?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Active reports whose <b>exact</b> position is within the distance (duplicate detection).</summary>
    Task<IReadOnlyList<SoulInNeed>> GetActiveNearExactPositionAsync(GpsCoordinate position, double distanceInMeters, CancellationToken cancellationToken = default);

    /// <summary>Active reports whose <b>public</b> (blurred) position is within the distance.</summary>
    Task<IReadOnlyList<SoulInNeed>> GetActiveNearbyAsync(GpsCoordinate position, double distanceInMeters, CancellationToken cancellationToken = default);

    /// <summary>Active reports the user reported or of which the user took charge of a need.</summary>
    Task<IReadOnlyList<SoulInNeed>> GetInvolvingAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SoulInNeed>> GetActiveWithoutActivitySinceAsync(DateTimeOffset threshold, int maxCount, CancellationToken cancellationToken = default);

    /// <summary>Active reports having a need taken charge of at or before the threshold.</summary>
    Task<IReadOnlyList<SoulInNeed>> GetActiveWithNeedTakenChargeSinceAsync(DateTimeOffset threshold, int maxCount, CancellationToken cancellationToken = default);

    Task<int> CountHelpedAsync(CancellationToken cancellationToken = default);

    Task<int> CountFulfilledNeedsAsync(CancellationToken cancellationToken = default);

    void Add(SoulInNeed soulInNeed);
}
