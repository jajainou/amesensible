using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.SoulsInNeed;

/// <summary>A Sensitive Soul confirms the Soul In Need is still there (postpones its expiry).</summary>
public sealed record ConfirmPresenceCommand(long SoulInNeedId) : IRequest<SoulInNeedDto>;

/// <summary>A Sensitive Soul takes charge of a need (scenario AS → AB): the exact position is disclosed to them.</summary>
public sealed record TakeChargeOfNeedCommand(long SoulInNeedId, long NeedId) : IRequest<SoulInNeedDto>;

/// <summary>The Sensitive Soul who took charge of a need gives it up.</summary>
public sealed record ReleaseNeedCommand(long SoulInNeedId, long NeedId) : IRequest<SoulInNeedDto>;

/// <summary>The help has been given: the need is fulfilled.</summary>
public sealed record FulfilNeedCommand(long SoulInNeedId, long NeedId) : IRequest<SoulInNeedDto>;

/// <summary>The reporter (or a moderator) cancels a need.</summary>
public sealed record CancelNeedCommand(long SoulInNeedId, long NeedId) : IRequest<SoulInNeedDto>;

/// <summary>The reporter (or a moderator) closes the report.</summary>
public sealed record CloseSoulInNeedCommand(long SoulInNeedId) : IRequest<SoulInNeedDto>;

/// <summary>A Sensitive Soul did not find the Soul In Need at the reported place.</summary>
public sealed record ReportAbsenceCommand(long SoulInNeedId) : IRequest<SoulInNeedDto>;

/// <summary>The Soul In Need moved: the reporter, a helper or a moderator moves the report.</summary>
public sealed record MoveSoulInNeedCommand(long SoulInNeedId, double Latitude, double Longitude) : IRequest<SoulInNeedDto>;

public sealed class SoulInNeedActionsHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ConfirmPresenceCommand, SoulInNeedDto>,
      IRequestHandler<TakeChargeOfNeedCommand, SoulInNeedDto>,
      IRequestHandler<ReleaseNeedCommand, SoulInNeedDto>,
      IRequestHandler<FulfilNeedCommand, SoulInNeedDto>,
      IRequestHandler<CancelNeedCommand, SoulInNeedDto>,
      IRequestHandler<CloseSoulInNeedCommand, SoulInNeedDto>,
      IRequestHandler<ReportAbsenceCommand, SoulInNeedDto>,
      IRequestHandler<MoveSoulInNeedCommand, SoulInNeedDto>
{
    public Task<SoulInNeedDto> Handle(ConfirmPresenceCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId, (s, _, now) => s.ConfirmPresence(now), cancellationToken);

    public async Task<SoulInNeedDto> Handle(TakeChargeOfNeedCommand request, CancellationToken cancellationToken)
    {
        var helper = currentUser.AsSensitiveSoul();
        var takenCharge = await soulInNeedRepository.CountNeedsTakenChargeByAsync(helper.Id, cancellationToken);

        return await Execute(request.SoulInNeedId, (s, user, now) =>
        {
            // Extending a commitment is always allowed.
            var extends = s.GetNeed(request.NeedId) is { Status: NeedStatus.TakenCharge } need && need.TakenChargeBy!.Is(user.Id);
            if (!extends && takenCharge >= Need.MaxTakenChargePerHelper)
                throw new DomainException("need.too-many-taken-charge",
                    $"A Sensitive Soul cannot take charge of more than {Need.MaxTakenChargePerHelper} needs at the same time.");

            s.TakeChargeOfNeed(request.NeedId, user, now);
        }, cancellationToken);
    }

    public Task<SoulInNeedDto> Handle(ReleaseNeedCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId, (s, user, now) => s.ReleaseNeed(request.NeedId, user, now), cancellationToken);

    public Task<SoulInNeedDto> Handle(FulfilNeedCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId, (s, user, now) => s.FulfilNeed(request.NeedId, user, now), cancellationToken);

    public Task<SoulInNeedDto> Handle(CancelNeedCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId, (s, user, now) => s.CancelNeed(request.NeedId, user, currentUser.IsAdmin(), now), cancellationToken);

    public Task<SoulInNeedDto> Handle(CloseSoulInNeedCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId, (s, user, now) => s.Close(user, currentUser.IsAdmin(), now), cancellationToken);

    public Task<SoulInNeedDto> Handle(ReportAbsenceCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId, (s, user, now) => s.ReportAbsence(user, now), cancellationToken);

    public Task<SoulInNeedDto> Handle(MoveSoulInNeedCommand request, CancellationToken cancellationToken) =>
        Execute(request.SoulInNeedId,
            (s, user, now) => s.Move(new GpsCoordinate(request.Latitude, request.Longitude), user, currentUser.IsAdmin(), now),
            cancellationToken);

    private async Task<SoulInNeedDto> Execute(
        long soulInNeedId,
        Action<SoulInNeed, SensitiveSoul, DateTimeOffset> action,
        CancellationToken cancellationToken)
    {
        var user = currentUser.AsSensitiveSoul();
        var soulInNeed = await soulInNeedRepository.GetRequiredAsync(soulInNeedId, cancellationToken);

        action(soulInNeed, user, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return SoulInNeedDto.From(soulInNeed, user.Id);
    }
}
