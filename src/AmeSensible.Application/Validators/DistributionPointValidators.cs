using AmeSensible.Application.Commands.DistributionPoints;
using AmeSensible.Application.Queries.DistributionPoints;
using AmeSensible.Domain.Aggregates;
using FluentValidation;

namespace AmeSensible.Application.Validators;

public sealed class DistributionPointInputValidator : AbstractValidator<DistributionPointInput>
{
    public DistributionPointInputValidator()
    {
        RuleFor(p => p.Name).NotEmpty().MaximumLength(DistributionPoint.NameMaxLength);
        RuleFor(p => p.Type).IsInEnum();
        RuleFor(p => p.Address).NotEmpty().MaximumLength(DistributionPoint.AddressMaxLength);
        RuleFor(p => p.Latitude).IsLatitude();
        RuleFor(p => p.Longitude).IsLongitude();
        RuleFor(p => p.Categories).NotEmpty();
        RuleForEach(p => p.Categories).IsInEnum();
        RuleFor(p => p.OpeningHours).MaximumLength(DistributionPoint.TextMaxLength);
        RuleFor(p => p.Contact).MaximumLength(DistributionPoint.ContactMaxLength);
        RuleFor(p => p.Description).MaximumLength(DistributionPoint.TextMaxLength);
    }
}

public sealed class CreateDistributionPointCommandValidator : AbstractValidator<CreateDistributionPointCommand>
{
    public CreateDistributionPointCommandValidator()
    {
        RuleFor(c => c.Point).NotNull().SetValidator(new DistributionPointInputValidator());
    }
}

public sealed class UpdateDistributionPointCommandValidator : AbstractValidator<UpdateDistributionPointCommand>
{
    public UpdateDistributionPointCommandValidator()
    {
        RuleFor(c => c.Id).IsId();
        RuleFor(c => c.Point).NotNull().SetValidator(new DistributionPointInputValidator());
    }
}

public sealed class SearchDistributionPointsNearbyQueryValidator : AbstractValidator<SearchDistributionPointsNearbyQuery>
{
    public SearchDistributionPointsNearbyQueryValidator()
    {
        RuleFor(q => q.Latitude).IsLatitude();
        RuleFor(q => q.Longitude).IsLongitude();
        RuleFor(q => q.DistanceInMeters).IsSearchDistance();
        RuleFor(q => q.Category).IsInEnum();
    }
}
