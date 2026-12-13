using AmeSensible.Application.Commands.AbuseReports;
using AmeSensible.Application.Commands.DistributionPoints;
using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Application.Commands.Offers;
using AmeSensible.Application.Commands.SoulsInNeed;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.AbuseReports;
using AmeSensible.Application.Queries.Intermediaries;
using AmeSensible.Application.Queries.Offers;
using AmeSensible.Domain.ValueObjects;
using AmeSensible.Specs.Support;
using Reqnroll;

namespace AmeSensible.Specs.StepDefinitions;

[Binding]
public sealed class DonationAbuseSteps(AppDriver driver, ScenarioState state)
{
    private const string Donor = "Generous";
    private readonly List<long> _collected = [];

    [Given(@"""(.*)"" is an approved intermediary")]
    public async Task GivenApprovedIntermediary(string name)
    {
        driver.Register(name, TestRoles.SensitiveSoul);
        var application = await driver.Send(name, new SubmitIntermediaryApplicationCommand(IntermediaryKind.Association, name, "0403.170.701", "Meals", true));
        await driver.Send(AppDriver.Moderator, new ApproveIntermediaryApplicationCommand(application.Id, null));
        driver.Register(name, TestRoles.Intermediary);
    }

    [Given(@"""(.*)"" accepts the charter")]
    public Task GivenAcceptsCharter(string actor) => driver.Send(actor, new AcceptCharterCommand());

    [When(@"""(.*)"" publishes a ""(.*)"" offer")]
    public Task WhenPublishes(string actor, string category) =>
        driver.TrySend(actor, new PublishOfferCommand(Enum.Parse<HelpCategory>(category), "Surplus", null, 50.85, 4.35));

    [When(@"""(.*)"" withdraws the offer ""(.*)""")]
    public Task WhenWithdraws(string actor, string title) => driver.TrySend(actor, new WithdrawOfferCommand(OfferId(title)));

    [Then(@"the offer ""(.*)"" is still ""(.*)""")]
    public async Task ThenStill(string title, string status) =>
        Assert.AreEqual(Enum.Parse<OfferStatus>(status), (await driver.Send(AppDriver.Moderator, new GetOfferQuery(OfferId(title)))).Status);

    [When(@"""(.*)"" distributes the offer ""(.*)"" at the distribution point ""(.*)""")]
    public Task WhenDistributesAtPoint(string actor, string title, string point) =>
        driver.TrySend(actor, new DistributeOfferAtPointCommand(OfferId(title), state.DistributionPoints[point].Id));

    [When(@"""(.*)"" declares the offer ""(.*)"" lost because it is ""(.*)"": ""(.*)""")]
    public Task WhenDeclaresLost(string actor, string title, string reason, string note) =>
        driver.TrySend(actor, new DeclareOfferLostCommand(OfferId(title), Enum.Parse<OfferLossReason>(reason), note));

    [Then(@"""(.*)"" sees that the offer ""(.*)"" was lost because it is ""(.*)"": ""(.*)""")]
    public async Task ThenSeesLoss(string actor, string title, string reason, string note)
    {
        var offer = await driver.Send(actor, new GetOfferQuery(OfferId(title)));
        Assert.AreEqual(Enum.Parse<OfferLossReason>(reason), offer.LossReason);
        Assert.AreEqual(note, offer.LossNote);
    }

    [When("the overdue reservations are released")]
    public Task WhenOverdueReleased() => driver.Send(null, new ReleaseOverdueReservationsCommand());

    [Given(@"""(.*)"" collected (\d+) other donations")]
    public async Task GivenCollected(string intermediary, int count)
    {
        // Already in its hands whatever its current allowance.
        await WithoutLimit(intermediary, async () =>
        {
            for (var i = 0; i < count; i++)
                _collected.Add(await Collect(intermediary));
        });
    }

    [Given(@"""(.*)"" distributed (\d+) donations")]
    public async Task GivenDistributed(string intermediary, int count)
    {
        var point = await DeclarePoint(intermediary);
        for (var i = 0; i < count; i++)
            await driver.Send(intermediary, new DistributeOfferAtPointCommand(await Collect(intermediary), point));
    }

    [Given(@"""(.*)"" distributed (\d+) donations of its own")]
    public async Task GivenDistributedOwn(string intermediary, int count)
    {
        var point = await DeclarePoint(intermediary);
        for (var i = 0; i < count; i++)
            await driver.Send(intermediary, new DistributeOfferAtPointCommand(await Publish(intermediary), point));
    }

    [Given(@"""(.*)"" published them again")]
    public async Task GivenPublishedAgain(string intermediary)
    {
        foreach (var id in _collected)
            await driver.Send(intermediary, new RepublishOfferCommand(id, 50.85, 4.35));
    }

    [Then(@"the allowance of ""(.*)"" is (\d+)")]
    public async Task ThenAllowance(string intermediary, int allowance) =>
        Assert.AreEqual(allowance, (await driver.Send(intermediary, new GetMyIntermediaryStandingQuery())).Allowance);

    [Given(@"""(.*)"" sets the allowance of ""(.*)"" to (\d+)")]
    public Task GivenSetsAllowance(string admin, string intermediary, int allowance) =>
        driver.Send(admin, new SetIntermediaryAllowanceCommand(driver.Actor(intermediary).Id, allowance));

    [When(@"""(.*)"" tries to set the allowance of ""(.*)"" to (\d+)")]
    public Task WhenSetsAllowance(string actor, string intermediary, int allowance) =>
        driver.TrySend(actor, new SetIntermediaryAllowanceCommand(driver.Actor(intermediary).Id, allowance));

    [Given(@"""(.*)"" suspended ""(.*)"" because ""(.*)""")]
    public Task GivenSuspended(string admin, string intermediary, string reason) =>
        driver.Send(admin, new SuspendIntermediaryCommand(driver.Actor(intermediary).Id, reason));

    [When(@"""(.*)"" suspends ""(.*)"" because ""(.*)""")]
    public Task WhenSuspends(string actor, string intermediary, string reason) =>
        driver.TrySend(actor, new SuspendIntermediaryCommand(driver.Actor(intermediary).Id, reason));

    [Given(@"""(.*)"" reinstates ""(.*)""")]
    public Task GivenReinstates(string admin, string intermediary) =>
        driver.Send(admin, new ReinstateIntermediaryCommand(driver.Actor(intermediary).Id));

    [Given(@"""(.*)"" reports the offer ""(.*)"" for ""(.*)""")]
    [When(@"""(.*)"" reports the offer ""(.*)"" for ""(.*)""")]
    public Task WhenReportsOffer(string actor, string title, string reason) =>
        TryReport(actor, new ReportAbuseCommand(OfferId(title), null, Enum.Parse<AbuseReason>(reason), "Seen on a second-hand website."));

    [When(@"""(.*)"" reports the distribution point ""(.*)"" for ""(.*)""")]
    public Task WhenReportsPoint(string actor, string point, string reason) =>
        TryReport(actor, new ReportAbuseCommand(null, state.DistributionPoints[point].Id, Enum.Parse<AbuseReason>(reason), "They ask for money."));

    [Then(@"""(.*)"" sees a pending report about ""(.*)""")]
    public async Task ThenSeesReport(string admin, string subject)
    {
        Assert.IsNull(driver.LastError, driver.LastError?.Message);
        var report = Assert.ContainsSingle(await Pending(admin));
        Assert.AreEqual(subject, report.SubjectName);
    }

    [When(@"""(.*)"" dismisses the report")]
    public async Task WhenDismisses(string admin) =>
        await driver.Send(admin, new ReviewAbuseReportCommand((await Pending(admin)).Single().Id, false, "Misunderstanding"));

    [Then("there is no pending report")]
    public async Task ThenNoPending() => Assert.IsEmpty(await Pending(AppDriver.Moderator));

    [When(@"""(.*)"" reads the abuse reports")]
    public Task WhenReads(string actor) => driver.TrySend(actor, new GetAbuseReportsQuery(AbuseReportStatus.Pending));

    [Given(@"""(.*)"" distributed (\d+) donations to Souls In Need reported by ""(.*)""")]
    public async Task GivenDistributedToReportedBy(string intermediary, int count, string reporter)
    {
        for (var i = 0; i < count; i++)
        {
            var report = await driver.Send(reporter, new ReportSoulInNeedCommand(
                50.85, 4.35, null, [new NeedInput(HelpCategory.Food, null, false)], ConfirmNew: true));
            var soul = report.SoulsInNeed.Single();
            await driver.Send(intermediary, new DistributeOfferCommand(await Collect(intermediary), soul.Id, soul.Needs.Single().Id));
        }
    }

    [Given(@"""(.*)"" lost (\d+) donations")]
    public async Task GivenLost(string intermediary, int count)
    {
        for (var i = 0; i < count; i++)
            await driver.Send(intermediary, new DeclareOfferLostCommand(await Collect(intermediary), OfferLossReason.Expired, null));
    }

    [Then(@"""(.*)"" is warned about ""(.*)"" because of ""(.*)""")]
    public async Task ThenWarned(string admin, string intermediary, string alert) =>
        Assert.AreEqual(Enum.Parse<IntermediaryAlert>(alert), Assert.ContainsSingle((await Overview(admin, intermediary)).Alerts));

    [Then(@"""(.*)"" is not warned about ""(.*)""")]
    public async Task ThenNotWarned(string admin, string intermediary) =>
        Assert.IsEmpty((await Overview(admin, intermediary)).Alerts);

    [Then(@"""(.*)"" is asked for news of the offer ""(.*)"" since (\d+) days")]
    public async Task ThenAskedForNews(string actor, string title, int days) =>
        Assert.AreEqual(driver.Clock.GetUtcNow().AddDays(-days), (await driver.Send(actor, new GetOfferQuery(OfferId(title)))).NewsExpectedAt);

    [Then(@"nobody is asked for news of the offer ""(.*)""")]
    public async Task ThenNotAsked(string title) =>
        Assert.IsNull((await driver.Send(AppDriver.Moderator, new GetOfferQuery(OfferId(title)))).NewsExpectedAt);

    [Then(@"""(.*)"" knows that the offer ""(.*)"" has been distributed, but not to whom")]
    public async Task ThenKnowsDistributed(string actor, string title)
    {
        var offer = await driver.Send(actor, new GetOfferQuery(OfferId(title)));
        Assert.AreEqual(OfferStatus.Distributed, offer.Status);
        Assert.IsNotNull(offer.DistributedAt);
        Assert.IsNull(offer.DistributedToSoulInNeedId);
    }

    private async Task<IntermediaryOverviewDto> Overview(string admin, string intermediary) =>
        (await driver.Send(admin, new GetIntermediariesQuery())).Single(i => i.Name == intermediary);

    private Task<IReadOnlyList<AbuseReportDto>> Pending(string admin) =>
        driver.Send(admin, new GetAbuseReportsQuery(AbuseReportStatus.Pending));

    private Task TryReport(string actor, ReportAbuseCommand command) => driver.TrySend(actor, command);

    private long OfferId(string title) => state.Offers[title].Id;

    private async Task WithoutLimit(string intermediary, Func<Task> action)
    {
        var id = driver.Actor(intermediary).Id;
        await driver.Send(AppDriver.Moderator, new SetIntermediaryAllowanceCommand(id, 500));
        await action();
        await driver.Send(AppDriver.Moderator, new SetIntermediaryAllowanceCommand(id, null));
    }

    private async Task<long> Publish(string donor) =>
        (await driver.Send(donor, new PublishOfferCommand(HelpCategory.Food, "Donation", null, 50.85, 4.35))).Id;

    private async Task<long> Collect(string intermediary)
    {
        var id = await Publish(Donor);
        var reserved = await driver.Send(intermediary, new ReserveOfferCommand(id));
        await driver.Send(Donor, new HandOverOfferCommand(id, reserved.HandoverCode!));
        return id;
    }

    private async Task<long> DeclarePoint(string intermediary) =>
        (await driver.Send(intermediary, new CreateDistributionPointCommand(new DistributionPointInput(
            "Point", DistributionPointType.SoupKitchen, "1 street", 50.85, 4.35, [HelpCategory.Food], null, null, null)))).Id;
}
