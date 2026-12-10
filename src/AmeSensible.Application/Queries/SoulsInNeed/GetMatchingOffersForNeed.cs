using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.SoulsInNeed;

/// <summary>
/// Matching: the offers that could fulfil a need — the available offers of the same category around the
/// Soul In Need, plus the offers of this category held in stock by the current user.
/// </summary>
public sealed record GetMatchingOffersForNeedQuery(long SoulInNeedId, long NeedId, int DistanceInMeters)
    : IRequest<IReadOnlyList<OfferDto>>;

public sealed class GetMatchingOffersForNeedHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IOfferRepository offerRepository,
    ICurrentUser currentUser)
    : IRequestHandler<GetMatchingOffersForNeedQuery, IReadOnlyList<OfferDto>>
{
    public async Task<IReadOnlyList<OfferDto>> Handle(GetMatchingOffersForNeedQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var soulInNeed = await soulInNeedRepository.GetRequiredAsync(request.SoulInNeedId, cancellationToken);
        var need = soulInNeed.GetNeed(request.NeedId);
        if (!soulInNeed.IsActive || !need.IsPending)
            return [];

        var around = soulInNeed.PublicPosition;
        var available = await offerRepository.GetAvailableNearbyAsync(around, request.DistanceInMeters, need.Category, cancellationToken);
        var myStock = (await offerRepository.GetInvolvingAsync(viewer.Id, cancellationToken))
            .Where(o => o.Status == OfferStatus.InStock && o.Holder.Is(viewer.Id) && o.Category == need.Category);

        return myStock
            .Concat(available)
            .DistinctBy(o => o.Id)
            .Select(o => OfferDto.From(o, viewer.Id, around))
            .OrderBy(o => o.HeldByMe ? 0 : 1).ThenBy(o => o.DistanceInMeters)
            .ToArray();
    }
}
