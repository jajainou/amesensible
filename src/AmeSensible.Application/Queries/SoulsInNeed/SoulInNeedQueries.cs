using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.SoulsInNeed;

/// <summary>
/// A Sensitive Soul searches the Souls In Need around a position (optionally with a pending need of a category).
/// The Souls In Need with an urgent need come first, then the closest.
/// </summary>
public sealed record SearchSoulsInNeedNearbyQuery(double Latitude, double Longitude, int DistanceInMeters, HelpCategory? Category = null)
    : IRequest<IReadOnlyList<SoulInNeedDto>>;

public sealed record GetSoulInNeedQuery(long Id) : IRequest<SoulInNeedDto>;

/// <summary>The Souls In Need the current user reported or is helping.</summary>
public sealed record GetMySoulsInNeedQuery : IRequest<IReadOnlyList<SoulInNeedDto>>;

public sealed class SoulInNeedQueriesHandler(ISoulInNeedRepository repository, ICurrentUser currentUser)
    : IRequestHandler<SearchSoulsInNeedNearbyQuery, IReadOnlyList<SoulInNeedDto>>,
      IRequestHandler<GetSoulInNeedQuery, SoulInNeedDto>,
      IRequestHandler<GetMySoulsInNeedQuery, IReadOnlyList<SoulInNeedDto>>
{
    public async Task<IReadOnlyList<SoulInNeedDto>> Handle(SearchSoulsInNeedNearbyQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var position = new GpsCoordinate(request.Latitude, request.Longitude);

        var nearby = await repository.GetActiveNearbyAsync(position, request.DistanceInMeters, cancellationToken);

        return nearby
            .Where(s => request.Category is null || s.Needs.Any(n => n.IsPending && n.Category == request.Category))
            .Select(s => SoulInNeedDto.From(s, viewer.Id, position))
            .OrderByDescending(s => s.HasUrgentNeed).ThenBy(s => s.DistanceInMeters)
            .ToArray();
    }

    public async Task<SoulInNeedDto> Handle(GetSoulInNeedQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var soulInNeed = await repository.GetRequiredAsync(request.Id, cancellationToken);

        // Ended reports are only visible to the people who were involved.
        if (!soulInNeed.IsActive && !soulInNeed.ReportedBy.Is(viewer.Id)
            && !soulInNeed.Needs.Any(n => n.TakenChargeBy?.Is(viewer.Id) ?? false) && !currentUser.IsAdmin())
            throw new NotFoundException("SoulInNeed", request.Id);

        return SoulInNeedDto.From(soulInNeed, viewer.Id);
    }

    public async Task<IReadOnlyList<SoulInNeedDto>> Handle(GetMySoulsInNeedQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.AsSensitiveSoul();
        var mine = await repository.GetInvolvingAsync(viewer.Id, cancellationToken);
        return mine
            .OrderByDescending(s => s.LastActivityAt)
            .Select(s => SoulInNeedDto.From(s, viewer.Id))
            .ToArray();
    }
}
