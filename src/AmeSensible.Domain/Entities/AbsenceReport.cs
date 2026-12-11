using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Entities;

/// <summary>
/// A Sensitive Soul went to the place where a Soul In Need was reported and did not find it.
/// Part of the <c>SoulInNeed</c> aggregate.
/// </summary>
public sealed class AbsenceReport : Entity
{
    // Required by EF Core
    private AbsenceReport()
    {
    }

    internal AbsenceReport(SensitiveSoul reportedBy, DateTimeOffset now)
    {
        ReportedBy = reportedBy;
        ReportedAt = now;
    }

    public SensitiveSoul ReportedBy { get; private set; } = null!;
    public DateTimeOffset ReportedAt { get; private set; }
}
