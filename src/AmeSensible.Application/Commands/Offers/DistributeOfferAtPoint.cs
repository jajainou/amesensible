using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.Services;
using MediatR;

namespace AmeSensible.Application.Commands.Offers;

/// <summary>An INT gives an offer it holds through one of its distribution points (PDD).</summary>
public sealed record DistributeOfferAtPointCommand(long OfferId, long DistributionPointId) : IRequest<OfferDto>;

public sealed class DistributeOfferAtPointHandler(
    IOfferRepository offerRepository,
    IDistributionPointRepository distributionPointRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<DistributeOfferAtPointCommand, OfferDto>
{
    public async Task<OfferDto> Handle(DistributeOfferAtPointCommand request, CancellationToken cancellationToken)
    {
        var helper = currentUser.AsSensitiveSoul();
        var offer = await offerRepository.GetRequiredAsync(request.OfferId, cancellationToken);
        var point = await distributionPointRepository.GetRequiredAsync(request.DistributionPointId, cancellationToken);

        HelpDistribution.DistributeAtPoint(offer, point, helper, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OfferDto.From(offer, helper.Id);
    }
}
