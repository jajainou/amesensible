using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Application.Queries.Intermediaries;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;
using FluentValidation;

namespace AmeSensible.Application.Validators;

public sealed class SubmitIntermediaryApplicationCommandValidator : AbstractValidator<SubmitIntermediaryApplicationCommand>
{
    public SubmitIntermediaryApplicationCommandValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.OrganizationName).NotEmpty().MaximumLength(IntermediaryApplication.OrganizationNameMaxLength);
        RuleFor(c => c.CharterAccepted).Equal(true);
        // Longer than the normalized number, to accept spaces and dots.
        RuleFor(c => c.RegistrationNumber).MaximumLength(2 * RegistrationNumber.MaxLength);
        RuleFor(c => c.RegistrationNumber).NotEmpty().When(c => c.Kind != IntermediaryKind.Individual);
        RuleFor(c => c.Motivation).NotEmpty().MaximumLength(IntermediaryApplication.MotivationMaxLength);
    }
}

public sealed class ApproveIntermediaryApplicationCommandValidator : AbstractValidator<ApproveIntermediaryApplicationCommand>
{
    public ApproveIntermediaryApplicationCommandValidator()
    {
        RuleFor(c => c.Id).IsId();
        RuleFor(c => c.Note).MaximumLength(IntermediaryApplication.NoteMaxLength);
    }
}

public sealed class RejectIntermediaryApplicationCommandValidator : AbstractValidator<RejectIntermediaryApplicationCommand>
{
    public RejectIntermediaryApplicationCommandValidator()
    {
        RuleFor(c => c.Id).IsId();
        RuleFor(c => c.Note).NotEmpty().MaximumLength(IntermediaryApplication.NoteMaxLength);
    }
}

public sealed class GetIntermediaryApplicationsQueryValidator : AbstractValidator<GetIntermediaryApplicationsQuery>
{
    public GetIntermediaryApplicationsQueryValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
    }
}
