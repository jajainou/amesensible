using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// A Sensitive Soul asks to become an INT (intermediary). An administrator reviews the application.
/// </summary>
public sealed class IntermediaryApplication : AggregateRoot
{
    public const int OrganizationNameMaxLength = 150;
    public const int MotivationMaxLength = 2000;
    public const int NoteMaxLength = 1000;

    // Required by EF Core
    private IntermediaryApplication()
    {
    }

    public SensitiveSoul Applicant { get; private set; } = null!;
    public IntermediaryKind Kind { get; private set; }
    public string OrganizationName { get; private set; } = null!;
    /// <summary>Official number of the organization, normalized. <c>null</c> for an individual.</summary>
    public string? RegistrationNumber { get; private set; }

    public string Motivation { get; private set; } = null!;
    /// <summary><c>null</c> for the applications submitted before the charter existed.</summary>
    public DateTimeOffset? CharterAcceptedAt { get; private set; }

    public IntermediaryApplicationStatus Status { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public SensitiveSoul? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewNote { get; private set; }

    public static IntermediaryApplication Submit(SensitiveSoul applicant, IntermediaryKind kind, string organizationName, string? registrationNumber, string motivation, bool charterAccepted, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(applicant);

        if (string.IsNullOrWhiteSpace(organizationName))
            throw new DomainException("intermediary-application.organization-required", "The organization name is required.");
        if (organizationName.Trim().Length > OrganizationNameMaxLength)
            throw new DomainException("intermediary-application.organization-too-long", $"The organization name cannot exceed {OrganizationNameMaxLength} characters.");
        if (string.IsNullOrWhiteSpace(motivation))
            throw new DomainException("intermediary-application.motivation-required", "The motivation is required.");
        if (motivation.Trim().Length > MotivationMaxLength)
            throw new DomainException("intermediary-application.motivation-too-long", $"The motivation cannot exceed {MotivationMaxLength} characters.");

        if (!charterAccepted)
            throw new DomainException("intermediary.charter-required", "The charter must be accepted to become an intermediary.");

        // An individual (or a group without legal existence) can apply: its allowance is low at first.
        var isOrganization = kind != IntermediaryKind.Individual;
        if (isOrganization && string.IsNullOrWhiteSpace(registrationNumber))
            throw new DomainException("intermediary-application.registration-number-required", "The registration number of the organization is required.");

        return new IntermediaryApplication
        {
            Applicant = applicant,
            Kind = kind,
            OrganizationName = organizationName.Trim(),
            RegistrationNumber = isOrganization ? ValueObjects.RegistrationNumber.Normalize(registrationNumber!) : null,
            Motivation = motivation.Trim(),
            Status = IntermediaryApplicationStatus.Pending,
            CharterAcceptedAt = now,
            SubmittedAt = now,
        };
    }

    public void Approve(SensitiveSoul reviewer, string? note, DateTimeOffset now) =>
        Review(reviewer, IntermediaryApplicationStatus.Approved, note, now);

    public void Reject(SensitiveSoul reviewer, string? note, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(note))
            throw new DomainException("intermediary-application.rejection-note-required", "A rejection must be explained.");
        Review(reviewer, IntermediaryApplicationStatus.Rejected, note, now);
    }

    private void Review(SensitiveSoul reviewer, IntermediaryApplicationStatus status, string? note, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reviewer);

        if (Status != IntermediaryApplicationStatus.Pending)
            throw new DomainException("intermediary-application.already-reviewed", "This application has already been reviewed.");
        if (Applicant.Is(reviewer.Id))
            throw new DomainForbiddenException("intermediary-application.self-review", "You cannot review your own application.");
        if (note?.Trim().Length > NoteMaxLength)
            throw new DomainException("intermediary-application.note-too-long", $"The note cannot exceed {NoteMaxLength} characters.");

        Status = status;
        ReviewedBy = reviewer;
        ReviewedAt = now;
        ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }
}
