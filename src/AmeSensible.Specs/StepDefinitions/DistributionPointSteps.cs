using AmeSensible.Application.Commands.DistributionPoints;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.DistributionPoints;
using AmeSensible.Domain.ValueObjects;
using AmeSensible.Specs.Support;
using Reqnroll;

namespace AmeSensible.Specs.StepDefinitions;

[Binding]
public sealed class DistributionPointSteps(AppDriver driver, ScenarioState state)
{
    private const string Number = @"(-?[\d.]+)";

    [Given(@"""(.*)"" declared the distribution point ""(.*)"" distributing ""(.*)"" at latitude " + Number + " and longitude " + Number)]
    public async Task GivenDeclared(string actor, string name, string categories, double latitude, double longitude) =>
        state.DistributionPoints[name] = await driver.Send(actor, Create(name, categories, latitude, longitude));

    [When(@"""(.*)"" declares the distribution point ""(.*)"" distributing ""(.*)"" at latitude " + Number + " and longitude " + Number)]
    public async Task WhenDeclares(string actor, string name, string categories, double latitude, double longitude)
    {
        if (await driver.TrySend(actor, Create(name, categories, latitude, longitude)) is { } point)
            state.DistributionPoints[name] = point;
    }

    [When(@"an anonymous visitor searches distribution points within (\d+) meters of latitude " + Number + " and longitude " + Number)]
    public async Task WhenSearches(int distance, double latitude, double longitude) =>
        state.DistributionPointsFound = await driver.Send(null, new SearchDistributionPointsNearbyQuery(latitude, longitude, distance));

    [When(@"an anonymous visitor searches ""(.*)"" distribution points within (\d+) meters of latitude " + Number + " and longitude " + Number)]
    public async Task WhenSearchesCategory(string category, int distance, double latitude, double longitude) =>
        state.DistributionPointsFound = await driver.Send(null,
            new SearchDistributionPointsNearbyQuery(latitude, longitude, distance, Enum.Parse<HelpCategory>(category)));

    [Then(@"the distribution point ""(.*)"" is listed")]
    public void ThenListed(string name) =>
        Assert.IsTrue(state.DistributionPointsFound.Any(p => p.Name == name), $"{name} is not listed.");

    [Then("no distribution point is listed")]
    public void ThenNoneListed() => Assert.IsEmpty(state.DistributionPointsFound);

    [Given(@"""(.*)"" closes the distribution point ""(.*)""")]
    [When(@"""(.*)"" closes the distribution point ""(.*)""")]
    public Task WhenCloses(string actor, string name) =>
        driver.TrySend(actor, new SetDistributionPointActiveCommand(state.DistributionPoints[name].Id, false));

    [Then(@"the distribution point ""(.*)"" is closed")]
    public async Task ThenClosed(string name)
    {
        Assert.IsNull(driver.LastError, driver.LastError?.Message);
        var point = await driver.Send(AppDriver.Moderator, new GetDistributionPointQuery(state.DistributionPoints[name].Id));
        Assert.IsFalse(point.IsActive);
    }

    [Then(@"the distribution point ""(.*)"" is published to the search engines")]
    public async Task ThenPublished(string name) =>
        Assert.Contains(state.DistributionPoints[name].Id, await driver.Send(null, new GetPublishedDistributionPointIdsQuery()));

    [Then(@"the distribution point ""(.*)"" is not published to the search engines")]
    public async Task ThenNotPublished(string name) =>
        Assert.DoesNotContain(state.DistributionPoints[name].Id, await driver.Send(null, new GetPublishedDistributionPointIdsQuery()));

    private static CreateDistributionPointCommand Create(string name, string categories, double latitude, double longitude) =>
        new(new DistributionPointInput(
            name,
            DistributionPointType.SoupKitchen,
            "1 rue de la Solidarité",
            latitude,
            longitude,
            categories.Split(',').Select(c => Enum.Parse<HelpCategory>(c.Trim())).ToArray(),
            "Mon-Fri 12:00-14:00",
            null,
            null));
}
