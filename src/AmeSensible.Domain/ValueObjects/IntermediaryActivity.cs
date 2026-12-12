namespace AmeSensible.Domain.ValueObjects;

/// <summary>What an INT did with the donations of others (its own donations are not counted).</summary>
/// <param name="InHands">Reserved, in stock or published again: not distributed yet.</param>
/// <param name="Dormant">In hands for so long that an administrator should look into it.</param>
/// <param name="ToSelfReportedSouls">Distributed to AB reported by the INT itself.</param>
public sealed record IntermediaryActivity(int InHands, int Distributed, int Lost, int Dormant = 0, int ToSelfReportedSouls = 0)
{
    public const int MinLossesToAlert = 3;
    public const double LossRateToAlert = 0.3;
    public const int MinSelfReportedToAlert = 5;
    public const double SelfReportedRateToAlert = 0.75;

    public static readonly IntermediaryActivity None = new(0, 0, 0);

    /// <summary>The points an administrator should check, given the abuse reports not dismissed.</summary>
    public IReadOnlyList<IntermediaryAlert> GetAlerts(int abuseReports)
    {
        var alerts = new List<IntermediaryAlert>();
        if (abuseReports > 0)
            alerts.Add(IntermediaryAlert.AbuseReports);
        if (Dormant > 0)
            alerts.Add(IntermediaryAlert.DormantStock);
        if (Lost >= MinLossesToAlert && Lost >= LossRateToAlert * (Lost + Distributed))
            alerts.Add(IntermediaryAlert.ManyLosses);
        if (ToSelfReportedSouls >= MinSelfReportedToAlert && ToSelfReportedSouls >= SelfReportedRateToAlert * Distributed)
            alerts.Add(IntermediaryAlert.SelfReportedSouls);
        return alerts;
    }
}
