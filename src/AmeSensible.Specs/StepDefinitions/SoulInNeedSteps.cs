using AmeSensible.Application.Commands.SoulsInNeed;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.SoulsInNeed;
using AmeSensible.Application.Queries.Stats;
using AmeSensible.Domain.ValueObjects;
using AmeSensible.Specs.Support;
using Microsoft.EntityFrameworkCore;
using Reqnroll;

namespace AmeSensible.Specs.StepDefinitions;

[Binding]
public sealed class SoulInNeedSteps(AppDriver driver, ScenarioState state)
{
    private const string Number = @"(-?[\d.]+)";
    private const double MetersPerDegreeOfLatitude = 111_320;

    private (double Latitude, double Longitude) _reportedPosition;
    private GpsCoordinate? _searchOrigin;

    [Given(@"""(.*)"" reported a Soul In Need at latitude " + Number + " and longitude " + Number + @" needing ""(.*)""")]
    public async Task GivenReported(string actor, double latitude, double longitude, string category)
    {
        var result = await driver.Send(actor, Report(latitude, longitude, category, confirmNew: true));
        state.SoulInNeed = result.SoulsInNeed.Single();
        _reportedPosition = (latitude, longitude);
    }

    [When(@"""(.*)"" reports a Soul In Need at latitude " + Number + " and longitude " + Number + @" needing ""(.*)""")]
    public Task WhenReports(string actor, double latitude, double longitude, string category) =>
        TryReport(actor, Report(latitude, longitude, category, confirmNew: false));

    [When(@"""(.*)"" confirms the report of a new Soul In Need at latitude " + Number + " and longitude " + Number + @" needing ""(.*)""")]
    public Task WhenConfirmsNewReport(string actor, double latitude, double longitude, string category) =>
        TryReport(actor, Report(latitude, longitude, category, confirmNew: true));

    [When(@"""(.*)"" reports a Soul In Need at latitude " + Number + " and longitude " + Number + " without any need")]
    public Task WhenReportsWithoutNeed(string actor, double latitude, double longitude) =>
        TryReport(actor, new ReportSoulInNeedCommand(latitude, longitude, null, []));

    [When(@"an anonymous visitor reports a Soul In Need at latitude " + Number + " and longitude " + Number + @" needing ""(.*)""")]
    public Task WhenAnonymousReports(double latitude, double longitude, string category) =>
        TryReport(null, Report(latitude, longitude, category, confirmNew: false));

    [Given(@"Souls In Need at about (\d+), (\d+) and (\d+) meters of latitude " + Number + " and longitude " + Number)]
    public async Task GivenSoulsInNeedAtDistances(int d1, int d2, int d3, double latitude, double longitude)
    {
        foreach (var distance in new[] { d1, d2, d3 })
            await driver.Send("Reporter", Report(latitude + distance / MetersPerDegreeOfLatitude, longitude, "Food", confirmNew: true));
    }

    [Then("a Soul In Need is created")]
    public void ThenCreated()
    {
        Assert.IsNull(driver.LastError, driver.LastError?.Message);
        Assert.IsTrue(state.LastReport!.Created);
        Assert.HasCount(1, state.LastReport.SoulsInNeed);
    }

    [Then("no Soul In Need is created")]
    public void ThenNotCreated()
    {
        Assert.IsNull(driver.LastError, driver.LastError?.Message);
        Assert.IsFalse(state.LastReport!.Created);
    }

    [Then("the Soul In Need already reported is returned")]
    public void ThenExistingReturned()
    {
        Assert.HasCount(1, state.LastReport!.SoulsInNeed);
        Assert.AreEqual(state.SoulInNeed!.Id, state.LastReport.SoulsInNeed[0].Id);
    }

    [When(@"""(.*)"" adds a ""(.*)"" need to the Soul In Need")]
    public async Task WhenAddsNeed(string actor, string category) =>
        state.SoulInNeed = await driver.Send(actor, new AddNeedCommand(state.SoulInNeed!.Id, Enum.Parse<HelpCategory>(category), null));

    [Then(@"the Soul In Need has an? ""(.*)"" ""(.*)"" need")]
    public async Task ThenHasNeed(string status, string category)
    {
        var soulInNeed = await Reload();
        Assert.IsTrue(
            soulInNeed.Needs.Any(n => n.Status == Enum.Parse<NeedStatus>(status) && n.Category == Enum.Parse<HelpCategory>(category)),
            $"No {status} {category} need in: {string.Join(", ", soulInNeed.Needs.Select(n => $"{n.Status} {n.Category}"))}");
    }

    [When(@"""(.*)"" searches Souls In Need within (\d+) meters of latitude " + Number + " and longitude " + Number)]
    public async Task WhenSearches(string actor, int distance, double latitude, double longitude)
    {
        _searchOrigin = new GpsCoordinate(latitude, longitude);
        state.SoulsInNeedFound = await driver.Send(actor, new SearchSoulsInNeedNearbyQuery(latitude, longitude, distance));
    }

    [Then(@"(\d+) Souls? In Need (?:is|are) listed")]
    public void ThenListed(int count) => Assert.HasCount(count, state.SoulsInNeedFound);

    [Then(@"they are all within (\d+) meters")]
    public void ThenAllWithin(int distance) =>
        Assert.IsTrue(state.SoulsInNeedFound.All(s => new GpsCoordinate(s.Latitude, s.Longitude).DistanceTo(_searchOrigin!) <= distance));

    [Then(@"""(.*)"" finds no Soul In Need within (\d+) meters of latitude " + Number + " and longitude " + Number)]
    public async Task ThenFindsNothing(string actor, int distance, double latitude, double longitude)
    {
        await WhenSearches(actor, distance, latitude, longitude);
        Assert.IsEmpty(state.SoulsInNeedFound);
    }

    [Then(@"""(.*)"" sees a blurred position of the Soul In Need")]
    public void ThenSeesBlurredPosition(string actor)
    {
        var found = state.SoulsInNeedFound.Single(s => s.Id == state.SoulInNeed!.Id);
        Assert.IsFalse(found.IsExactPosition);
        Assert.AreEqual(Math.Round(_reportedPosition.Latitude, GpsCoordinate.BlurredDecimals), found.Latitude, 1e-9);
        Assert.AreEqual(Math.Round(_reportedPosition.Longitude, GpsCoordinate.BlurredDecimals), found.Longitude, 1e-9);
    }

    [When(@"""(.*)"" looks at the Soul In Need")]
    public async Task WhenLooksAt(string actor) =>
        state.SoulInNeed = await driver.Send(actor, new GetSoulInNeedQuery(state.SoulInNeed!.Id));

    [Then(@"""(.*)"" sees the exact position of the Soul In Need")]
    public async Task ThenSeesExactPosition(string actor)
    {
        var seen = await driver.Send(actor, new GetSoulInNeedQuery(state.SoulInNeed!.Id));
        Assert.IsTrue(seen.IsExactPosition);
        Assert.AreEqual(_reportedPosition.Latitude, seen.Latitude, 1e-9);
        Assert.AreEqual(_reportedPosition.Longitude, seen.Longitude, 1e-9);
    }

    [When(@"""(.*)"" takes charge of the ""(.*)"" need")]
    [Given(@"""(.*)"" took charge of the ""(.*)"" need")]
    public async Task WhenTakesCharge(string actor, string category) =>
        state.SoulInNeed = await driver.Send(actor, new TakeChargeOfNeedCommand(state.SoulInNeed!.Id, state.NeedId(category)));

    [When(@"""(.*)"" tries to take charge of the ""(.*)"" need")]
    public Task WhenTriesToTakeCharge(string actor, string category) =>
        driver.TrySend(actor, new TakeChargeOfNeedCommand(state.SoulInNeed!.Id, state.NeedId(category)));

    [Given(@"""(.*)"" took charge of the needs of (\d+) other Souls In Need")]
    public async Task GivenTookChargeOfOthers(string actor, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var other = (await driver.Send("Reporter", Report(10 + i, 10, "Food", confirmNew: true))).SoulsInNeed.Single();
            await driver.Send(actor, new TakeChargeOfNeedCommand(other.Id, other.Needs[0].Id));
        }
    }

    [When(@"""(.*)"" fulfils the ""(.*)"" need")]
    public Task WhenFulfils(string actor, string category) =>
        driver.TrySend(actor, new FulfilNeedCommand(state.SoulInNeed!.Id, state.NeedId(category)));

    [Given(@"""(.*)"" confirms the Soul In Need is still there")]
    public async Task GivenConfirmsPresence(string actor) =>
        state.SoulInNeed = await driver.Send(actor, new ConfirmPresenceCommand(state.SoulInNeed!.Id));

    [When("the inactive reports are expired")]
    public Task WhenExpired() => driver.Send(null, new ExpireInactiveSoulsInNeedCommand());

    [Then(@"the Soul In Need is ""(.*)""")]
    public async Task ThenStatus(string status) =>
        Assert.AreEqual(Enum.Parse<SoulInNeedStatus>(status), (await Reload()).Status);

    [Then("its exact position has been erased")]
    public async Task ThenExactPositionErased()
    {
        var soulInNeed = await driver.Inspect(db => db.SoulsInNeed.SingleAsync(s => s.Id == state.SoulInNeed!.Id));
        Assert.AreEqual(soulInNeed.PublicPosition, soulInNeed.ExactPosition);
        Assert.AreNotEqual(_reportedPosition.Latitude, soulInNeed.ExactPosition.Latitude);
    }

    [Then(@"the impact counts (\d+) Souls? In Need helped")]
    public async Task ThenImpact(int count) =>
        Assert.AreEqual(count, (await driver.Send(null, new GetImpactStatsQuery())).SoulsHelped);

    [Given(@"""(.*)"" reported a Soul In Need at latitude " + Number + " and longitude " + Number + @" urgently needing ""(.*)""")]
    public async Task GivenReportedUrgent(string actor, double latitude, double longitude, string category)
    {
        var command = new ReportSoulInNeedCommand(latitude, longitude, null,
            [new NeedInput(Enum.Parse<HelpCategory>(category), null, IsUrgent: true)], ConfirmNew: true);
        state.SoulInNeed = (await driver.Send(actor, command)).SoulsInNeed.Single();
        _reportedPosition = (latitude, longitude);
    }

    [Then("the first Soul In Need listed has an urgent need")]
    public void ThenFirstListedIsUrgent()
    {
        Assert.IsTrue(state.SoulsInNeedFound[0].HasUrgentNeed);
        Assert.IsTrue(state.SoulsInNeedFound[0].Needs.Any(n => n.IsUrgent));
    }

    [When(@"""(.*)"" adds an urgent ""(.*)"" need to the Soul In Need")]
    public async Task WhenAddsUrgentNeed(string actor, string category) =>
        state.SoulInNeed = await driver.Send(actor, new AddNeedCommand(state.SoulInNeed!.Id, Enum.Parse<HelpCategory>(category), null, IsUrgent: true));

    [Then(@"the ""(.*)"" need (is|is not) urgent")]
    public async Task ThenNeedUrgency(string category, string verb)
    {
        var need = (await Reload()).Needs.Single(n => n.Category == Enum.Parse<HelpCategory>(category));
        Assert.AreEqual(verb == "is", need.IsUrgent);
    }

    [When("the overdue taken charges are released")]
    public Task WhenOverdueReleased() => driver.Send(null, new ReleaseOverdueTakenChargesCommand());

    [Then(@"""(.*)"" no longer sees the exact position of the Soul In Need")]
    public async Task ThenNoLongerSeesExactPosition(string actor) =>
        Assert.IsFalse((await driver.Send(actor, new GetSoulInNeedQuery(state.SoulInNeed!.Id))).IsExactPosition);

    [Given(@"""(.*)"" does not find the Soul In Need")]
    [When(@"""(.*)"" does not find the Soul In Need")]
    public Task WhenDoesNotFind(string actor) =>
        driver.Send(actor, new ReportAbsenceCommand(state.SoulInNeed!.Id));

    [Then(@"the Soul In Need has (\d+) absence reports?")]
    public async Task ThenAbsenceReports(int count) =>
        Assert.AreEqual(count, (await Reload()).AbsenceReportsCount);

    [When(@"""(.*)"" moves the Soul In Need to latitude " + Number + " and longitude " + Number)]
    public async Task WhenMoves(string actor, double latitude, double longitude)
    {
        var moved = await driver.TrySend(actor, new MoveSoulInNeedCommand(state.SoulInNeed!.Id, latitude, longitude));
        if (moved is null)
            return;

        state.SoulInNeed = moved;
        _reportedPosition = (latitude, longitude);
    }

    [Then(@"""(.*)"" finds (\d+) Souls? In Need within (\d+) meters of latitude " + Number + " and longitude " + Number)]
    public async Task ThenFinds(string actor, int count, int distance, double latitude, double longitude)
    {
        await WhenSearches(actor, distance, latitude, longitude);
        Assert.HasCount(count, state.SoulsInNeedFound);
    }

    private Task<SoulInNeedDto> Reload() => driver.Send(AppDriver.Moderator, new GetSoulInNeedQuery(state.SoulInNeed!.Id));

    private static ReportSoulInNeedCommand Report(double latitude, double longitude, string category, bool confirmNew) =>
        new(latitude, longitude, null, [new NeedInput(Enum.Parse<HelpCategory>(category), null)], confirmNew);

    private async Task TryReport(string? actor, ReportSoulInNeedCommand command)
    {
        state.LastReport = await driver.TrySend(actor, command);
        if (state.LastReport is { Created: true })
            state.SoulInNeed = state.LastReport.SoulsInNeed[0];
    }
}
