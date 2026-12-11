using AmeSensible.Application.Commands.SoulsInNeed;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.SoulsInNeed;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using FluentValidation;

namespace AmeSensible.Application.Validators;

public sealed class NeedInputValidator : AbstractValidator<NeedInput>
{
    public NeedInputValidator()
    {
        RuleFor(n => n.Category).IsInEnum();
        RuleFor(n => n.Description).MaximumLength(Need.DescriptionMaxLength);
    }
}

public sealed class ReportSoulInNeedCommandValidator : AbstractValidator<ReportSoulInNeedCommand>
{
    public const int MaxNeeds = 10;

    public ReportSoulInNeedCommandValidator()
    {
        RuleFor(c => c.Latitude).IsLatitude();
        RuleFor(c => c.Longitude).IsLongitude();
        RuleFor(c => c.Description).MaximumLength(SoulInNeed.DescriptionMaxLength);
        RuleFor(c => c.Needs).NotNull().NotEmpty().Must(n => n.Count <= MaxNeeds)
            .WithMessage($"A Soul In Need is reported with 1 to {MaxNeeds} needs.");
        RuleForEach(c => c.Needs).SetValidator(new NeedInputValidator());
    }
}

public sealed class AddNeedCommandValidator : AbstractValidator<AddNeedCommand>
{
    public AddNeedCommandValidator()
    {
        RuleFor(c => c.SoulInNeedId).IsId();
        RuleFor(c => c.Category).IsInEnum();
        RuleFor(c => c.Description).MaximumLength(Need.DescriptionMaxLength);
    }
}

public sealed class MoveSoulInNeedCommandValidator : AbstractValidator<MoveSoulInNeedCommand>
{
    public MoveSoulInNeedCommandValidator()
    {
        RuleFor(c => c.SoulInNeedId).IsId();
        RuleFor(c => c.Latitude).IsLatitude();
        RuleFor(c => c.Longitude).IsLongitude();
    }
}

public sealed class SearchSoulsInNeedNearbyQueryValidator : AbstractValidator<SearchSoulsInNeedNearbyQuery>
{
    public SearchSoulsInNeedNearbyQueryValidator()
    {
        RuleFor(q => q.Latitude).IsLatitude();
        RuleFor(q => q.Longitude).IsLongitude();
        RuleFor(q => q.DistanceInMeters).IsSearchDistance();
        RuleFor(q => q.Category).IsInEnum();
    }
}

public sealed class GetMatchingOffersForNeedQueryValidator : AbstractValidator<GetMatchingOffersForNeedQuery>
{
    public GetMatchingOffersForNeedQueryValidator()
    {
        RuleFor(q => q.SoulInNeedId).IsId();
        RuleFor(q => q.NeedId).IsId();
        RuleFor(q => q.DistanceInMeters).IsSearchDistance();
    }
}
