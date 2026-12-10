using AmeSensible.Application.DTOs;

namespace AmeSensible.Specs.Support;

/// <summary>Data shared between the step definitions of a scenario.</summary>
public sealed class ScenarioState
{
    public SoulInNeedDto? SoulInNeed { get; set; }

    public ReportSoulInNeedResult? LastReport { get; set; }

    public IReadOnlyList<SoulInNeedDto> SoulsInNeedFound { get; set; } = [];

    public Dictionary<string, OfferDto> Offers { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<OfferDto> OffersFound { get; set; } = [];

    public Dictionary<string, DistributionPointDto> DistributionPoints { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<DistributionPointDto> DistributionPointsFound { get; set; } = [];

    public IntermediaryApplicationDto? Application { get; set; }

    public long NeedId(string category) =>
        SoulInNeed?.Needs.First(n => n.Category.ToString().Equals(category, StringComparison.OrdinalIgnoreCase)).Id
        ?? throw new InvalidOperationException("No Soul In Need in the scenario.");
}
