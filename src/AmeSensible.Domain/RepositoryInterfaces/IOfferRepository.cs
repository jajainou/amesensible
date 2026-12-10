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

    Task<int> CountDistributedAsync(CancellationToken cancellationToken = default);

    void Add(Offer offer);
}
