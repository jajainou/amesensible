using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;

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
}
