using AmeSensible.Application.Commands.Offers;
using AmeSensible.Application.Queries.Offers;
using AmeSensible.Domain.Aggregates;
using FluentValidation;

namespace AmeSensible.Application.Validators;

public sealed class PublishOfferCommandValidator : AbstractValidator<PublishOfferCommand>
{
    public PublishOfferCommandValidator()
    {
        RuleFor(c => c.Category).IsInEnum();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(Offer.TitleMaxLength);
        RuleFor(c => c.Description).MaximumLength(Offer.DescriptionMaxLength);
        RuleFor(c => c.Latitude).IsLatitude();
        RuleFor(c => c.Longitude).IsLongitude();
    }
}

public sealed class RepublishOfferCommandValidator : AbstractValidator<RepublishOfferCommand>
{
    public RepublishOfferCommandValidator()
    {
        RuleFor(c => c.OfferId).IsId();
        RuleFor(c => c.Latitude).IsLatitude();
        RuleFor(c => c.Longitude).IsLongitude();
    }
}

public sealed class HandOverOfferCommandValidator : AbstractValidator<HandOverOfferCommand>
{
    public HandOverOfferCommandValidator()
    {
        RuleFor(c => c.OfferId).IsId();
        // Longer than the code, to accept spaces.
        RuleFor(c => c.Code).NotEmpty().MaximumLength(2 * Offer.HandoverCodeLength);
    }
}

public sealed class DistributeOfferCommandValidator : AbstractValidator<DistributeOfferCommand>
{
    public DistributeOfferCommandValidator()
    {
        RuleFor(c => c.OfferId).IsId();
        RuleFor(c => c.SoulInNeedId).IsId();
        RuleFor(c => c.NeedId).IsId();
    }
}

public sealed class DistributeOfferAtPointCommandValidator : AbstractValidator<DistributeOfferAtPointCommand>
{
    public DistributeOfferAtPointCommandValidator()
    {
        RuleFor(c => c.OfferId).IsId();
        RuleFor(c => c.DistributionPointId).IsId();
    }
}

public sealed class DeclareOfferLostCommandValidator : AbstractValidator<DeclareOfferLostCommand>
{
    public DeclareOfferLostCommandValidator()
    {
        RuleFor(c => c.OfferId).IsId();
        RuleFor(c => c.Reason).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(Offer.LossNoteMaxLength);
    }
}

public sealed class SearchOffersNearbyQueryValidator : AbstractValidator<SearchOffersNearbyQuery>
{
    public SearchOffersNearbyQueryValidator()
    {
        RuleFor(q => q.Latitude).IsLatitude();
        RuleFor(q => q.Longitude).IsLongitude();
        RuleFor(q => q.DistanceInMeters).IsSearchDistance();
        RuleFor(q => q.Category).IsInEnum();
    }
}

public sealed class GetMatchingNeedsForOfferQueryValidator : AbstractValidator<GetMatchingNeedsForOfferQuery>
{
    public GetMatchingNeedsForOfferQueryValidator()
    {
        RuleFor(q => q.OfferId).IsId();
        RuleFor(q => q.Latitude).IsLatitude();
        RuleFor(q => q.Longitude).IsLongitude();
        RuleFor(q => q.DistanceInMeters).IsSearchDistance();
    }
}
