using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

public sealed record DistributionPointDto(
    long Id,
    string Name,
    DistributionPointType Type,
    string Address,
    double Latitude,
    double Longitude,
    string? OpeningHours,
    string? Contact,
    string? Description,
    IReadOnlyList<HelpCategory> Categories,
    bool IsActive,
    bool ManagedByMe,
    double? DistanceInMeters)
{
    public static DistributionPointDto From(DistributionPoint point, string? viewerId, GpsCoordinate? origin = null) => new(
        point.Id,
        point.Name,
        point.Type,
        point.Address,
        point.Position.Latitude,
        point.Position.Longitude,
        point.OpeningHours,
        point.Contact,
        point.Description,
        point.Categories.Order().ToArray(),
        point.IsActive,
        viewerId is not null && point.IsManagedBy(viewerId),
        origin is null ? null : Math.Round(origin.DistanceTo(point.Position)));
}
