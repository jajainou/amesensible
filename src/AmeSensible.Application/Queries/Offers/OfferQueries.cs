using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.Offers;

public sealed record SearchOffersNearbyQuery(double Latitude, double Longitude, int DistanceInMeters, HelpCategory? Category = null)
    : IRequest<IReadOnlyList<OfferDto>>;

public sealed record GetOfferQuery(long Id) : IRequest<OfferDto>;

/// <summary>The offers the current user gave, holds, reserved or handed over.</summary>
public sealed record GetMyOffersQuery : IRequest<IReadOnlyList<OfferDto>>;

/// <summary>
/// Matching: the Souls In Need around a position having a pending need of the offer's category
/// (open, or taken charge of by the current user).
/// </summary>
public sealed record GetMatchingNeedsForOfferQuery(long OfferId, double Latitude, double Longitude, int DistanceInMeters)
    : IRequest<IReadOnlyList<SoulInNeedDto>>;

public sealed class OfferQueriesHandler(
    IOfferRepository offerRepository,
    ISoulInNeedRepository soulInNeedRepository,
    ICurrentUser currentUser)
    : IRequestHandler<SearchOffersNearbyQuery, IReadOnlyList<OfferDto>>,
      IRequestHandler<GetOfferQuery, OfferDto>,
      IRequestHandler<GetMyOffersQuery, IReadOnlyList<OfferDto>>,
      IRequestHandler<GetMatchingNeedsForOfferQuery, IReadOnlyList<SoulInNeedDto>>
{
    public async Task<IReadOnlyList<OfferDto>> Handle(SearchOffersNearbyQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var position = new GpsCoordinate(request.Latitude, request.Longitude);
        var offers = await offerRepository.GetAvailableNearbyAsync(position, request.DistanceInMeters, request.Category, cancellationToken);
        return offers
            .Select(o => OfferDto.From(o, viewer.Id, position))
            .OrderBy(o => o.DistanceInMeters)
            .ToArray();
    }

    public async Task<OfferDto> Handle(GetOfferQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var offer = await offerRepository.GetRequiredAsync(request.Id, cancellationToken);

        // Offers that are not public any more are only visible to the people involved.
        if (offer.Status is not (OfferStatus.Available or OfferStatus.Reserved) && !offer.IsInvolved(viewer.Id) && !currentUser.IsAdmin())
            throw new NotFoundException(nameof(Offer), request.Id);

        return OfferDto.From(offer, viewer.Id);
    }

    public async Task<IReadOnlyList<OfferDto>> Handle(GetMyOffersQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var offers = await offerRepository.GetInvolvingAsync(viewer.Id, cancellationToken);
        return offers
            .OrderByDescending(o => o.UpdatedAt)
            .Select(o => OfferDto.From(o, viewer.Id))
            .ToArray();
    }

    public async Task<IReadOnlyList<SoulInNeedDto>> Handle(GetMatchingNeedsForOfferQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var offer = await offerRepository.GetRequiredAsync(request.OfferId, cancellationToken);
        if (!offer.Holder.Is(viewer.Id))
            throw new ForbiddenAccessException("offer.not-holder", "Only the holder of the offer can look for matching needs.");

        var position = new GpsCoordinate(request.Latitude, request.Longitude);
        var nearby = await soulInNeedRepository.GetActiveNearbyAsync(position, request.DistanceInMeters, cancellationToken);

        bool Matches(Domain.Entities.Need n) =>
            n.Category == offer.Category
            && (n.Status == NeedStatus.Open || (n.Status == NeedStatus.TakenCharge && n.TakenChargeBy!.Is(viewer.Id)));

        return nearby
            .Where(s => s.Needs.Any(Matches))
            .Select(s => SoulInNeedDto.From(s, viewer.Id, position, Matches))
            .OrderBy(s => s.DistanceInMeters)
            .ToArray();
    }
}
