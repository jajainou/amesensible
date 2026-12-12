using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

/// <summary>
/// An INT as seen by the administrators. The alerts and the reports are never disclosed to the INT itself:
/// see <see cref="IntermediaryStandingDto"/>.
/// </summary>
public sealed record IntermediaryOverviewDto(
    string UserId,
    string Name,
    int InHands,
    int Distributed,
    int Lost,
    int Dormant,
    int ToSelfReportedSouls,
    int AbuseReports,
    IReadOnlyList<IntermediaryAlert> Alerts,
    int Allowance,
    int? CustomAllowance,
    bool IsSuspended,
    DateTimeOffset? SuspendedAt,
    string? SuspensionReason)
{
    public static IntermediaryOverviewDto From(IntermediaryStanding standing, IntermediaryActivity activity, int abuseReports) => new(
        standing.Intermediary.Id,
        standing.Intermediary.DisplayName,
        activity.InHands,
        activity.Distributed,
        activity.Lost,
        activity.Dormant,
        activity.ToSelfReportedSouls,
        abuseReports,
        activity.GetAlerts(abuseReports),
        standing.AllowanceFor(activity.Distributed),
        standing.CustomAllowance,
        standing.IsSuspended,
        standing.SuspendedAt,
        standing.SuspensionReason);
}
