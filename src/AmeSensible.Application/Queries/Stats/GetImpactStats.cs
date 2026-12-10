using AmeSensible.Application.DTOs;
using AmeSensible.Domain.RepositoryInterfaces;
using MediatR;

namespace AmeSensible.Application.Queries.Stats;

/// <summary>Public figures showing the impact of the network.</summary>
public sealed record GetImpactStatsQuery : IRequest<ImpactStatsDto>;

public sealed class GetImpactStatsHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IOfferRepository offerRepository,
    IDistributionPointRepository distributionPointRepository)
    : IRequestHandler<GetImpactStatsQuery, ImpactStatsDto>
{
    public async Task<ImpactStatsDto> Handle(GetImpactStatsQuery request, CancellationToken cancellationToken) => new(
        await soulInNeedRepository.CountHelpedAsync(cancellationToken),
        await soulInNeedRepository.CountFulfilledNeedsAsync(cancellationToken),
        await offerRepository.CountDistributedAsync(cancellationToken),
        await distributionPointRepository.CountActiveAsync(cancellationToken));
}
