using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.Intermediaries;

/// <summary>An INT commits itself not to sell the donations, if it did not when applying.</summary>
public sealed record AcceptCharterCommand : IRequest<IntermediaryStandingDto>;

/// <summary>An administrator suspends an INT: it cannot reserve any more, and its reservations are released.</summary>
public sealed record SuspendIntermediaryCommand(string UserId, string Reason) : IRequest<IntermediaryStandingDto>;

public sealed record ReinstateIntermediaryCommand(string UserId) : IRequest<IntermediaryStandingDto>;

/// <summary>An administrator sets the allowance of an INT (<c>null</c>: back to the progressive one).</summary>
public sealed record SetIntermediaryAllowanceCommand(string UserId, int? Allowance) : IRequest<IntermediaryStandingDto>;

public sealed class IntermediaryStandingCommandsHandler(
    IIntermediaryStandingRepository standingRepository,
    IIntermediaryApplicationRepository applicationRepository,
    IOfferRepository offerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<AcceptCharterCommand, IntermediaryStandingDto>,
      IRequestHandler<SuspendIntermediaryCommand, IntermediaryStandingDto>,
      IRequestHandler<ReinstateIntermediaryCommand, IntermediaryStandingDto>,
      IRequestHandler<SetIntermediaryAllowanceCommand, IntermediaryStandingDto>
{
    public async Task<IntermediaryStandingDto> Handle(AcceptCharterCommand request, CancellationToken cancellationToken)
    {
        currentUser.EnsureIntermediary();
        var me = currentUser.AsSensitiveSoul();
        var now = timeProvider.GetUtcNow();

        var standing = await standingRepository.GetOrAddAsync(me, cancellationToken);
        standing.AcceptCharter(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return IntermediaryStandingDto.From(standing, await offerRepository.GetActivityAsync(me.Id, now, cancellationToken));
    }

    public Task<IntermediaryStandingDto> Handle(SuspendIntermediaryCommand request, CancellationToken cancellationToken) =>
        Execute(request.UserId, async (standing, admin) =>
        {
            var now = timeProvider.GetUtcNow();
            standing.Suspend(admin, request.Reason, now);
            foreach (var offer in await offerRepository.GetReservedByAsync(request.UserId, cancellationToken))
                offer.ReleaseReservation(now);
        }, cancellationToken);

    public Task<IntermediaryStandingDto> Handle(ReinstateIntermediaryCommand request, CancellationToken cancellationToken) =>
        Execute(request.UserId, (standing, admin) =>
        {
            standing.Reinstate(admin);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task<IntermediaryStandingDto> Handle(SetIntermediaryAllowanceCommand request, CancellationToken cancellationToken) =>
        Execute(request.UserId, (standing, admin) =>
        {
            standing.SetCustomAllowance(admin, request.Allowance);
            return Task.CompletedTask;
        }, cancellationToken);

    private async Task<IntermediaryStandingDto> Execute(string userId, Func<IntermediaryStanding, SensitiveSoul, Task> action, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();
        var standing = await standingRepository.GetByUserAsync(userId, cancellationToken) ?? await Create(userId, cancellationToken);

        await action(standing, currentUser.AsSensitiveSoul());
        // Single SaveChanges = single transaction for the standing and the released offers.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return IntermediaryStandingDto.From(standing, await offerRepository.GetActivityAsync(userId, timeProvider.GetUtcNow(), cancellationToken));
    }

    private async Task<IntermediaryStanding> Create(string userId, CancellationToken cancellationToken)
    {
        var application = (await applicationRepository.GetByApplicantAsync(userId, cancellationToken))
            .FirstOrDefault(a => a.Status == IntermediaryApplicationStatus.Approved)
            ?? throw new NotFoundException("Intermediary", userId);

        var standing = IntermediaryStanding.For(application.Applicant);
        standingRepository.Add(standing);
        return standing;
    }
}
