using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.Offers;

/// <summary>A Sensitive Soul publishes a donation (surplus, item, skill…).</summary>
public sealed record PublishOfferCommand(
    HelpCategory Category,
    string Title,
    string? Description,
    double Latitude,
    double Longitude) : IRequest<OfferDto>;

public sealed class PublishOfferHandler(
    IOfferRepository offerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<PublishOfferCommand, OfferDto>
{
    public async Task<OfferDto> Handle(PublishOfferCommand request, CancellationToken cancellationToken)
    {
        var donor = currentUser.AsSensitiveSoul();
        var offer = Offer.Publish(
            donor,
            request.Category,
            request.Title,
            request.Description,
            new GpsCoordinate(request.Latitude, request.Longitude),
            timeProvider.GetUtcNow());

        offerRepository.Add(offer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OfferDto.From(offer, donor.Id);
    }
}
