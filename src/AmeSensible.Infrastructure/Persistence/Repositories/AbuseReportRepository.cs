using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class AbuseReportRepository(AmeSensibleDbContext context) : IAbuseReportRepository
{
    public Task<AbuseReport?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        context.AbuseReports.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AbuseReport>> GetByStatusAsync(AbuseReportStatus status, CancellationToken cancellationToken = default) =>
        await context.AbuseReports
            .Where(r => r.Status == status)
            .OrderBy(r => r.ReportedAt)
            .Take(500)
            .ToListAsync(cancellationToken);

    public Task<bool> HasPendingAsync(string reporterId, long? offerId, long? distributionPointId, CancellationToken cancellationToken = default) =>
        context.AbuseReports.AnyAsync(
            r => r.Status == AbuseReportStatus.Pending
                 && r.Reporter.Id == reporterId
                 && r.OfferId == offerId
                 && r.DistributionPointId == distributionPointId,
            cancellationToken);

    public async Task<IReadOnlyDictionary<string, int>> CountNotDismissedAsync(IReadOnlyCollection<string> subjectIds, CancellationToken cancellationToken = default) =>
        await context.AbuseReports
            .Where(r => r.Status != AbuseReportStatus.Dismissed && subjectIds.Contains(r.Subject.Id))
            .GroupBy(r => r.Subject.Id)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.UserId, g => g.Count, cancellationToken);

    public void Add(AbuseReport report) => context.AbuseReports.Add(report);
}
