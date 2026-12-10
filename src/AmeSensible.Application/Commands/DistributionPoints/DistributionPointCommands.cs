using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.DistributionPoints;

public sealed record DistributionPointInput(
    string Name,
    DistributionPointType Type,
    string Address,
    double Latitude,
    double Longitude,
    IReadOnlyList<HelpCategory> Categories,
    string? OpeningHours,
    string? Contact,
    string? Description)
{
    internal DistributionPointDetails ToDetails() => new(
        Name, Type, Address, new GpsCoordinate(Latitude, Longitude), Categories, OpeningHours, Contact, Description);
}

/// <summary>An INT declares a distribution point it manages.</summary>
public sealed record CreateDistributionPointCommand(DistributionPointInput Point) : IRequest<DistributionPointDto>;

/// <summary>The manager (or an admin) updates a distribution point.</summary>
public sealed record UpdateDistributionPointCommand(long Id, DistributionPointInput Point) : IRequest<DistributionPointDto>;

/// <summary>The manager (or an admin) opens or closes a distribution point.</summary>
public sealed record SetDistributionPointActiveCommand(long Id, bool Active) : IRequest<DistributionPointDto>;

public sealed class DistributionPointCommandsHandler(
    IDistributionPointRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<CreateDistributionPointCommand, DistributionPointDto>,
      IRequestHandler<UpdateDistributionPointCommand, DistributionPointDto>,
      IRequestHandler<SetDistributionPointActiveCommand, DistributionPointDto>
{
    public async Task<DistributionPointDto> Handle(CreateDistributionPointCommand request, CancellationToken cancellationToken)
    {
        currentUser.EnsureIntermediary();
        var manager = currentUser.AsSensitiveSoul();

        var point = DistributionPoint.Create(manager, request.Point.ToDetails(), timeProvider.GetUtcNow());
        repository.Add(point);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DistributionPointDto.From(point, manager.Id);
    }

    public Task<DistributionPointDto> Handle(UpdateDistributionPointCommand request, CancellationToken cancellationToken) =>
        Execute(request.Id, (p, user, isAdmin, now) => p.Update(user, isAdmin, request.Point.ToDetails(), now), cancellationToken);

    public Task<DistributionPointDto> Handle(SetDistributionPointActiveCommand request, CancellationToken cancellationToken) =>
        Execute(request.Id, (p, user, isAdmin, now) => p.SetActive(user, isAdmin, request.Active, now), cancellationToken);

    private async Task<DistributionPointDto> Execute(
        long id,
        Action<DistributionPoint, SensitiveSoul, bool, DateTimeOffset> action,
        CancellationToken cancellationToken)
    {
        currentUser.EnsureIntermediary();
        var user = currentUser.AsSensitiveSoul();
        var point = await repository.GetRequiredAsync(id, cancellationToken);

        action(point, user, currentUser.IsAdmin(), timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DistributionPointDto.From(point, user.Id);
    }
}
