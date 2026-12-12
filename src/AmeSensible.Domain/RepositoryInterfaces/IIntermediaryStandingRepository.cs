using AmeSensible.Domain.Aggregates;

namespace AmeSensible.Domain.RepositoryInterfaces;

/// <summary>
/// Repository of the <see cref="IntermediaryStanding"/> aggregate root.
/// </summary>
public interface IIntermediaryStandingRepository
{
    /// <summary>The standing of an INT, <c>null</c> if it never reserved anything nor was managed by an administrator.</summary>
    Task<IntermediaryStanding?> GetByUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IntermediaryStanding>> GetAllAsync(CancellationToken cancellationToken = default);

    void Add(IntermediaryStanding standing);
}
