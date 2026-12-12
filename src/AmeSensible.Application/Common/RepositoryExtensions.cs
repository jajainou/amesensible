using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.Common;

internal static class RepositoryExtensions
{
    public static async Task<SoulInNeed> GetRequiredAsync(this ISoulInNeedRepository repository, long id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(SoulInNeed), id);

    public static async Task<Offer> GetRequiredAsync(this IOfferRepository repository, long id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(Offer), id);

    public static async Task<DistributionPoint> GetRequiredAsync(this IDistributionPointRepository repository, long id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(DistributionPoint), id);

    public static async Task<IntermediaryApplication> GetRequiredAsync(this IIntermediaryApplicationRepository repository, long id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(IntermediaryApplication), id);

    /// <summary>The standing of an INT, created on its first use.</summary>
    public static async Task<IntermediaryStanding> GetOrAddAsync(this IIntermediaryStandingRepository repository, SensitiveSoul intermediary, CancellationToken cancellationToken)
    {
        var standing = await repository.GetByUserAsync(intermediary.Id, cancellationToken);
        if (standing is null)
        {
            standing = IntermediaryStanding.For(intermediary);
            repository.Add(standing);
        }

        return standing;
    }

    public static async Task<AbuseReport> GetRequiredAsync(this IAbuseReportRepository repository, long id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(nameof(AbuseReport), id);

    public static async Task<IntermediaryActivity> GetActivityAsync(this IOfferRepository repository, string userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await repository.GetActivityAsync([userId], now, cancellationToken)).GetValueOrDefault(userId, IntermediaryActivity.None);
}
