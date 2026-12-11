using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

/// <summary>
/// A Soul In Need as seen by a given viewer: the exact position is only disclosed when the domain allows it.
/// </summary>
public sealed record SoulInNeedDto(
    long Id,
    double Latitude,
    double Longitude,
    bool IsExactPosition,
    string? Description,
    SoulInNeedStatus Status,
    DateTimeOffset ReportedAt,
    DateTimeOffset LastActivityAt,
    DateTimeOffset ExpiresAt,
    bool ReportedByMe,
    double? DistanceInMeters,
    bool HasUrgentNeed,
    int AbsenceReportsCount,
    bool AbsenceReportedByMe,
    IReadOnlyList<NeedDto> Needs)
{
    public static SoulInNeedDto From(SoulInNeed soulInNeed, string? viewerId, GpsCoordinate? origin = null, Func<Need, bool>? needFilter = null)
    {
        var exact = viewerId is not null && soulInNeed.CanSeeExactPosition(viewerId);
        var position = exact ? soulInNeed.ExactPosition : soulInNeed.PublicPosition;

        return new SoulInNeedDto(
            soulInNeed.Id,
            position.Latitude,
            position.Longitude,
            exact,
            soulInNeed.Description,
            soulInNeed.Status,
            soulInNeed.ReportedAt,
            soulInNeed.LastActivityAt,
            soulInNeed.LastActivityAt + SoulInNeed.InactivityPeriod,
            viewerId is not null && soulInNeed.ReportedBy.Is(viewerId),
            origin is null ? null : Math.Round(origin.DistanceTo(soulInNeed.PublicPosition)),
            soulInNeed.HasUrgentNeed,
            soulInNeed.AbsenceReports.Count,
            viewerId is not null && soulInNeed.HasReportedAbsence(viewerId),
            soulInNeed.Needs
                .Where(needFilter ?? (_ => true))
                .OrderBy(n => n.Status).ThenByDescending(n => n.IsUrgent).ThenBy(n => n.CreatedAt)
                .Select(n => NeedDto.From(n, viewerId))
                .ToArray());
    }
}

public sealed record NeedDto(
    long Id,
    HelpCategory Category,
    string? Description,
    bool IsUrgent,
    NeedStatus Status,
    DateTimeOffset CreatedAt,
    string? TakenChargeBy,
    bool TakenChargeByMe,
    DateTimeOffset? TakenChargeUntil,
    DateTimeOffset? FulfilledAt,
    long? FulfilledWithOfferId)
{
    public static NeedDto From(Need need, string? viewerId) => new(
        need.Id,
        need.Category,
        need.Description,
        need.IsUrgent,
        need.Status,
        need.CreatedAt,
        need.TakenChargeBy?.DisplayName,
        viewerId is not null && (need.TakenChargeBy?.Is(viewerId) ?? false),
        need.TakenChargeUntil,
        need.FulfilledAt,
        need.FulfilledWithOfferId);
}

public sealed record NeedInput(HelpCategory Category, string? Description, bool IsUrgent = false);

public sealed record ReportSoulInNeedResult(bool Created, IReadOnlyList<SoulInNeedDto> SoulsInNeed);
