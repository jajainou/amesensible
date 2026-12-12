using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

/// <summary>Only disclosed to the administrators.</summary>
public sealed record AbuseReportDto(
    long Id,
    string ReporterName,
    string SubjectName,
    long? OfferId,
    long? DistributionPointId,
    AbuseReason Reason,
    string Description,
    AbuseReportStatus Status,
    DateTimeOffset ReportedAt,
    string? ReviewedByName,
    string? ReviewNote)
{
    public static AbuseReportDto From(AbuseReport report) => new(
        report.Id,
        report.Reporter.DisplayName,
        report.Subject.DisplayName,
        report.OfferId,
        report.DistributionPointId,
        report.Reason,
        report.Description,
        report.Status,
        report.ReportedAt,
        report.ReviewedBy?.DisplayName,
        report.ReviewNote);
}
