using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

public sealed record IntermediaryApplicationDto(
    long Id,
    string ApplicantName,
    IntermediaryKind Kind,
    string OrganizationName,
    string? RegistrationNumber,
    string Motivation,
    IntermediaryApplicationStatus Status,
    DateTimeOffset SubmittedAt,
    string? ReviewedByName,
    DateTimeOffset? ReviewedAt,
    string? ReviewNote,
    IReadOnlyList<string> SameNumberApplicants)
{
    /// <param name="application">The application.</param>
    /// <param name="sameNumberApplicants">Other people who applied with the same number (only for the administrators).</param>
    public static IntermediaryApplicationDto From(IntermediaryApplication application, IReadOnlyList<string>? sameNumberApplicants = null) => new(
        application.Id,
        application.Applicant.DisplayName,
        application.Kind,
        application.OrganizationName,
        application.RegistrationNumber,
        application.Motivation,
        application.Status,
        application.SubmittedAt,
        application.ReviewedBy?.DisplayName,
        application.ReviewedAt,
        application.ReviewNote,
        sameNumberApplicants ?? []);
}
