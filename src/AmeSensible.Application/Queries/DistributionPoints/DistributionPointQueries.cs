using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.DistributionPoints;

/// <summary>
/// Scenario AB → PDD: anybody (even anonymous) looks for the distribution points around a position.
/// </summary>
public sealed record SearchDistributionPointsNearbyQuery(double Latitude, double Longitude, int DistanceInMeters, HelpCategory? Category = null)
    : IRequest<IReadOnlyList<DistributionPointDto>>;

public sealed record GetDistributionPointQuery(long Id) : IRequest<DistributionPointDto>;

/// <summary>The distribution points managed by the current INT.</summary>
public sealed record GetMyDistributionPointsQuery : IRequest<IReadOnlyList<DistributionPointDto>>;

public sealed class DistributionPointQueriesHandler(IDistributionPointRepository repository, ICurrentUser currentUser)
    : IRequestHandler<SearchDistributionPointsNearbyQuery, IReadOnlyList<DistributionPointDto>>,
      IRequestHandler<GetDistributionPointQuery, DistributionPointDto>,
      IRequestHandler<GetMyDistributionPointsQuery, IReadOnlyList<DistributionPointDto>>
{
    public async Task<IReadOnlyList<DistributionPointDto>> Handle(SearchDistributionPointsNearbyQuery request, CancellationToken cancellationToken)
    {
        var position = new GpsCoordinate(request.Latitude, request.Longitude);
        var points = await repository.GetActiveNearbyAsync(position, request.DistanceInMeters, request.Category, cancellationToken);
        return points
            .Select(p => DistributionPointDto.From(p, currentUser.Id, position))
            .OrderBy(p => p.DistanceInMeters)
            .ToArray();
    }

    public async Task<DistributionPointDto> Handle(GetDistributionPointQuery request, CancellationToken cancellationToken)
    {
        var point = await repository.GetRequiredAsync(request.Id, cancellationToken);
        if (!point.IsActive && !(currentUser.Id is { } id && point.IsManagedBy(id)) && !currentUser.IsAdmin())
            throw new NotFoundException(nameof(DistributionPoint), request.Id);

        return DistributionPointDto.From(point, currentUser.Id);
    }

    public async Task<IReadOnlyList<DistributionPointDto>> Handle(GetMyDistributionPointsQuery request, CancellationToken cancellationToken)
    {
        var manager = currentUser.AsSensitiveSoul();
        var points = await repository.GetManagedByAsync(manager.Id, cancellationToken);
        return points.OrderBy(p => p.Name).Select(p => DistributionPointDto.From(p, manager.Id)).ToArray();
    }
}
