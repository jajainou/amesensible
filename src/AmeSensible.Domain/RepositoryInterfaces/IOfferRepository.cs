using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.RepositoryInterfaces;

/// <summary>
/// Repository of the <see cref="Offer"/> aggregate root.
/// </summary>
public interface IOfferRepository
{
    Task<Offer?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Available offers whose public position is within the distance.</summary>
    Task<IReadOnlyList<Offer>> GetAvailableNearbyAsync(GpsCoordinate position, double distanceInMeters, HelpCategory? category, CancellationToken cancellationToken = default);

    /// <summary>Offers the user gave, holds, reserved or handed over.</summary>
    Task<IReadOnlyList<Offer>> GetInvolvingAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Offers reserved at or before the threshold and still not handed over.</summary>
    Task<IReadOnlyList<Offer>> GetReservedSinceAsync(DateTimeOffset threshold, int maxCount, CancellationToken cancellationToken = default);

    /// <summary>Offers the user reserved and has not collected yet.</summary>
    Task<IReadOnlyList<Offer>> GetReservedByAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>What each INT did with the donations of others. The users without any activity are absent.</summary>
    Task<IReadOnlyDictionary<string, IntermediaryActivity>> GetActivityAsync(IReadOnlyCollection<string> userIds, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<int> CountDistributedAsync(CancellationToken cancellationToken = default);

    void Add(Offer offer);
}
