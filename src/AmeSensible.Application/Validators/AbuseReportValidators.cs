using AmeSensible.Application.Commands.AbuseReports;
using AmeSensible.Application.Queries.AbuseReports;
using AmeSensible.Domain.Aggregates;
using FluentValidation;

namespace AmeSensible.Application.Validators;

public sealed class ReportAbuseCommandValidator : AbstractValidator<ReportAbuseCommand>
{
    public ReportAbuseCommandValidator()
    {
        RuleFor(c => c.OfferId).Must((c, _) => c.OfferId is null != c.DistributionPointId is null)
            .WithMessage("Report either an offer or a distribution point.");
        RuleFor(c => c.Reason).IsInEnum();
        RuleFor(c => c.Description).NotEmpty().MaximumLength(AbuseReport.DescriptionMaxLength);
    }
}

public sealed class ReviewAbuseReportCommandValidator : AbstractValidator<ReviewAbuseReportCommand>
{
    public ReviewAbuseReportCommandValidator()
    {
        RuleFor(c => c.Id).IsId();
        RuleFor(c => c.Note).MaximumLength(AbuseReport.NoteMaxLength);
    }
}

public sealed class GetAbuseReportsQueryValidator : AbstractValidator<GetAbuseReportsQuery>
{
    public GetAbuseReportsQueryValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
    }
}
