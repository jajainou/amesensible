using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.RepositoryInterfaces;

/// <summary>
/// Repository of the <see cref="AbuseReport"/> aggregate root.
/// </summary>
public interface IAbuseReportRepository
{
    Task<AbuseReport?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>The oldest first.</summary>
    Task<IReadOnlyList<AbuseReport>> GetByStatusAsync(AbuseReportStatus status, CancellationToken cancellationToken = default);

    /// <summary>Whether the user already has a pending report about this offer or distribution point.</summary>
    Task<bool> HasPendingAsync(string reporterId, long? offerId, long? distributionPointId, CancellationToken cancellationToken = default);

    /// <summary>Number of reports not dismissed (pending or upheld) about each user. The users without any are absent.</summary>
    Task<IReadOnlyDictionary<string, int>> CountNotDismissedAsync(IReadOnlyCollection<string> subjectIds, CancellationToken cancellationToken = default);

    void Add(AbuseReport report);
}
