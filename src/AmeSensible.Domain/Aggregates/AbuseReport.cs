using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// A Sensitive Soul suspects an abuse (resale, fake distribution…) about an offer or a PDD.
/// It has no automatic effect: an administrator decides. The reported person never knows who reported.
/// </summary>
public sealed class AbuseReport : AggregateRoot
{
    public const int DescriptionMaxLength = 1000;
    public const int NoteMaxLength = 1000;

    // Required by EF Core
    private AbuseReport()
    {
    }

    public SensitiveSoul Reporter { get; private set; } = null!;

    /// <summary>The person reported, at the time of the report.</summary>
    public SensitiveSoul Subject { get; private set; } = null!;

    public long? OfferId { get; private set; }
    public long? DistributionPointId { get; private set; }
    public AbuseReason Reason { get; private set; }
    public string Description { get; private set; } = null!;
    public AbuseReportStatus Status { get; private set; }
    public DateTimeOffset ReportedAt { get; private set; }
    public SensitiveSoul? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewNote { get; private set; }

    public static AbuseReport About(Offer offer, SensitiveSoul reporter, AbuseReason reason, string description, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(reporter);

        var report = Create(offer.CounterpartOf(reporter.Id), reporter, reason, description, now);
        report.OfferId = offer.Id;
        return report;
    }

    public static AbuseReport About(DistributionPoint point, SensitiveSoul reporter, AbuseReason reason, string description, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(point);
        ArgumentNullException.ThrowIfNull(reporter);

        var report = Create(point.IsManagedBy(reporter.Id) ? null : point.Manager, reporter, reason, description, now);
        report.DistributionPointId = point.Id;
        return report;
    }

    public void Review(SensitiveSoul reviewer, bool upheld, string? note, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reviewer);

        if (Status != AbuseReportStatus.Pending)
            throw new DomainException("abuse-report.already-reviewed", "This report has already been reviewed.");
        if (Subject.Is(reviewer.Id))
            throw new DomainForbiddenException("abuse-report.self-review", "You cannot review a report about yourself.");
        if (note?.Trim().Length > NoteMaxLength)
            throw new DomainException("abuse-report.note-too-long", $"The note cannot exceed {NoteMaxLength} characters.");

        Status = upheld ? AbuseReportStatus.Upheld : AbuseReportStatus.Dismissed;
        ReviewedBy = reviewer;
        ReviewedAt = now;
        ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private static AbuseReport Create(SensitiveSoul? subject, SensitiveSoul reporter, AbuseReason reason, string description, DateTimeOffset now)
    {
        if (subject is null)
            throw new DomainException("abuse-report.no-one-to-report", "Nobody else is involved.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("abuse-report.description-required", "Describe what happened.");
        if (description.Trim().Length > DescriptionMaxLength)
            throw new DomainException("abuse-report.description-too-long", $"The description cannot exceed {DescriptionMaxLength} characters.");

        return new AbuseReport
        {
            Reporter = reporter,
            Subject = subject,
            Reason = reason,
            Description = description.Trim(),
            Status = AbuseReportStatus.Pending,
            ReportedAt = now,
        };
    }
}
