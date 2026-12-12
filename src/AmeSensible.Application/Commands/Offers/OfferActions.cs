using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.Offers;

/// <summary>An INT reserves an offer to collect it (scenarios AS → INT and INT → INT).</summary>
public sealed record ReserveOfferCommand(long OfferId) : IRequest<OfferDto>;

/// <summary>The INT who reserved the offer, or its holder, cancels the reservation.</summary>
public sealed record CancelOfferReservationCommand(long OfferId) : IRequest<OfferDto>;

/// <summary>The holder confirms the offer has been handed over to the INT who reserved it.</summary>
public sealed record HandOverOfferCommand(long OfferId) : IRequest<OfferDto>;

/// <summary>An INT publishes again an offer it holds so that another INT can collect it.</summary>
public sealed record RepublishOfferCommand(long OfferId, double Latitude, double Longitude) : IRequest<OfferDto>;

/// <summary>The donor withdraws the offer, as long as nobody received it.</summary>
public sealed record WithdrawOfferCommand(long OfferId) : IRequest<OfferDto>;

/// <summary>The INT who received the offer explains why it could not be distributed.</summary>
public sealed record DeclareOfferLostCommand(long OfferId, OfferLossReason Reason, string? Note) : IRequest<OfferDto>;

public sealed class OfferActionsHandler(
    IOfferRepository offerRepository,
    IIntermediaryStandingRepository standingRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ReserveOfferCommand, OfferDto>,
      IRequestHandler<CancelOfferReservationCommand, OfferDto>,
      IRequestHandler<HandOverOfferCommand, OfferDto>,
      IRequestHandler<RepublishOfferCommand, OfferDto>,
      IRequestHandler<WithdrawOfferCommand, OfferDto>,
      IRequestHandler<DeclareOfferLostCommand, OfferDto>
{
    public async Task<OfferDto> Handle(ReserveOfferCommand request, CancellationToken cancellationToken)
    {
        currentUser.EnsureIntermediary();
        var intermediary = currentUser.AsSensitiveSoul();

        var standing = await standingRepository.GetByUserAsync(intermediary.Id, cancellationToken);
        if (standing is null)
        {
            standing = IntermediaryStanding.For(intermediary);
            standingRepository.Add(standing);
        }

        var activity = await offerRepository.GetActivityAsync(intermediary.Id, cancellationToken);
        standing.AuthorizeReservation(activity, timeProvider.GetUtcNow());

        // Saved together with the standing, which prevents simultaneous reservations from exceeding the allowance.
        return await Execute(request.OfferId, (o, user, now) => o.Reserve(user, now), cancellationToken);
    }

    public Task<OfferDto> Handle(CancelOfferReservationCommand request, CancellationToken cancellationToken) =>
        Execute(request.OfferId, (o, user, now) => o.CancelReservation(user, now), cancellationToken);

    public Task<OfferDto> Handle(HandOverOfferCommand request, CancellationToken cancellationToken) =>
        Execute(request.OfferId, (o, user, now) => o.HandOver(user, now), cancellationToken);

    public Task<OfferDto> Handle(RepublishOfferCommand request, CancellationToken cancellationToken) =>
        Execute(request.OfferId,
            (o, user, now) => o.Republish(user, new GpsCoordinate(request.Latitude, request.Longitude), now),
            cancellationToken);

    public Task<OfferDto> Handle(WithdrawOfferCommand request, CancellationToken cancellationToken) =>
        Execute(request.OfferId, (o, user, now) => o.Withdraw(user, now), cancellationToken);

    public Task<OfferDto> Handle(DeclareOfferLostCommand request, CancellationToken cancellationToken) =>
        Execute(request.OfferId, (o, user, now) => o.DeclareLost(user, request.Reason, request.Note, now), cancellationToken);

    private async Task<OfferDto> Execute(long offerId, Action<Offer, SensitiveSoul, DateTimeOffset> action, CancellationToken cancellationToken)
    {
        var user = currentUser.AsSensitiveSoul();
        var offer = await offerRepository.GetRequiredAsync(offerId, cancellationToken);

        action(offer, user, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OfferDto.From(offer, user.Id);
    }
}
