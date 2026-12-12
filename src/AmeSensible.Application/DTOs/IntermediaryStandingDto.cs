using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

/// <summary>Only disclosed to the INT itself and to the administrators.</summary>
public sealed record IntermediaryStandingDto(
    string UserId,
    string Name,
    int InHands,
    int Distributed,
    int Lost,
    int Allowance,
    int? CustomAllowance,
    DateTimeOffset? CharterAcceptedAt,
    bool IsSuspended,
    DateTimeOffset? SuspendedAt,
    string? SuspensionReason)
{
    public static IntermediaryStandingDto From(IntermediaryStanding standing, IntermediaryActivity activity) => new(
        standing.Intermediary.Id,
        standing.Intermediary.DisplayName,
        activity.InHands,
        activity.Distributed,
        activity.Lost,
        standing.AllowanceFor(activity.Distributed),
        standing.CustomAllowance,
        standing.CharterAcceptedAt,
        standing.IsSuspended,
        standing.SuspendedAt,
        standing.SuspensionReason);
}
