using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using MediatR;

namespace AmeSensible.Application.Commands.Offers;

/// <summary>
/// System job: the offers reserved for more than <see cref="Offer.ReservationDuration"/> without being handed over
/// are available again. Returns the number of released offers.
/// </summary>
public sealed record ReleaseOverdueReservationsCommand(int BatchSize = 200) : IRequest<int>;

public sealed class ReleaseOverdueReservationsHandler(
    IOfferRepository offerRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ReleaseOverdueReservationsCommand, int>
{
    public async Task<int> Handle(ReleaseOverdueReservationsCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var overdue = await offerRepository.GetReservedSinceAsync(now - Offer.ReservationDuration, request.BatchSize, cancellationToken);

        foreach (var offer in overdue)
            offer.ReleaseOverdueReservation(now);

        if (overdue.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return overdue.Count;
    }
}
