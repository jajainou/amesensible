using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.DTOs;

public sealed record IntermediaryApplicationDto(
    long Id,
    string ApplicantName,
    IntermediaryKind Kind,
    string OrganizationName,
    string Motivation,
    IntermediaryApplicationStatus Status,
    DateTimeOffset SubmittedAt,
    string? ReviewedByName,
    DateTimeOffset? ReviewedAt,
    string? ReviewNote)
{
    public static IntermediaryApplicationDto From(IntermediaryApplication application) => new(
        application.Id,
        application.Applicant.DisplayName,
        application.Kind,
        application.OrganizationName,
        application.Motivation,
        application.Status,
        application.SubmittedAt,
        application.ReviewedBy?.DisplayName,
        application.ReviewedAt,
        application.ReviewNote);
}
