using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Domain.Aggregates;
using FluentValidation;

namespace AmeSensible.Application.Validators;

public sealed class SuspendIntermediaryCommandValidator : AbstractValidator<SuspendIntermediaryCommand>
{
    public SuspendIntermediaryCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(IntermediaryStanding.ReasonMaxLength);
    }
}

public sealed class SetIntermediaryAllowanceCommandValidator : AbstractValidator<SetIntermediaryAllowanceCommand>
{
    public SetIntermediaryAllowanceCommandValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.Allowance).InclusiveBetween(1, IntermediaryStanding.MaxCustomAllowance);
    }
}
