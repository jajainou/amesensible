using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.RepositoryInterfaces;

/// <summary>
/// Repository of the <see cref="IntermediaryApplication"/> aggregate root.
/// </summary>
public interface IIntermediaryApplicationRepository
{
    Task<IntermediaryApplication?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IntermediaryApplication>> GetByApplicantAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IntermediaryApplication>> GetByStatusAsync(IntermediaryApplicationStatus status, CancellationToken cancellationToken = default);

    void Add(IntermediaryApplication application);
}
