using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.Services;
using MediatR;

namespace AmeSensible.Application.Commands.Offers;

/// <summary>
/// The holder of an offer (AS or INT) gives it to a Soul In Need to fulfil one of its needs.
/// Updates two aggregates in a single unit of work.
/// </summary>
public sealed record DistributeOfferCommand(long OfferId, long SoulInNeedId, long NeedId) : IRequest<OfferDto>;

public sealed class DistributeOfferHandler(
    IOfferRepository offerRepository,
    ISoulInNeedRepository soulInNeedRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<DistributeOfferCommand, OfferDto>
{
    public async Task<OfferDto> Handle(DistributeOfferCommand request, CancellationToken cancellationToken)
    {
        var helper = currentUser.AsSensitiveSoul();
        var offer = await offerRepository.GetRequiredAsync(request.OfferId, cancellationToken);
        var soulInNeed = await soulInNeedRepository.GetRequiredAsync(request.SoulInNeedId, cancellationToken);

        HelpDistribution.Distribute(offer, soulInNeed, request.NeedId, helper, timeProvider.GetUtcNow());

        // Single SaveChanges = single transaction for both aggregates.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OfferDto.From(offer, helper.Id);
    }
}
