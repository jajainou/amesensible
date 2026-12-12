using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Application.Queries.Intermediaries;
using AmeSensible.Domain.ValueObjects;
using AmeSensible.Specs.Support;
using Reqnroll;

namespace AmeSensible.Specs.StepDefinitions;

[Binding]
public sealed class IntermediarySteps(AppDriver driver, ScenarioState state)
{
    [Given(@"""(.*)"" applied to become an intermediary for the ""(.*)"" ""(.*)""")]
    public async Task GivenApplied(string actor, string kind, string organization) =>
        state.Application = await driver.Send(actor, Apply(kind, organization));

    [When(@"""(.*)"" applies to become an intermediary for the ""([^""]*)"" ""([^""]*)""")]
    public Task WhenApplies(string actor, string kind, string organization) => driver.TrySend(actor, Apply(kind, organization));

    [When(@"""(.*)"" applies to become an intermediary for the ""(.*)"" ""(.*)"" without registration number")]
    public Task WhenAppliesWithoutNumber(string actor, string kind, string organization) =>
        driver.TrySend(actor, Apply(kind, organization, null));

    [When(@"""(.*)"" applies to become an intermediary for the ""(.*)"" ""(.*)"" with the registration number ""(.*)""")]
    public Task WhenAppliesWithNumber(string actor, string kind, string organization, string number) =>
        driver.TrySend(actor, Apply(kind, organization, number));

    [When(@"""(.*)"" applies to become an intermediary for the ""(.*)"" ""(.*)"" without accepting the charter")]
    public Task WhenAppliesWithoutCharter(string actor, string kind, string organization) =>
        driver.TrySend(actor, Apply(kind, organization, charterAccepted: false));

    [Then(@"""(.*)"" sees that the application of ""(.*)"" uses the same number as ""(.*)""")]
    public async Task ThenSameNumber(string admin, string applicant, string other)
    {
        var pending = await driver.Send(admin, new GetIntermediaryApplicationsQuery(IntermediaryApplicationStatus.Pending));
        Assert.AreEqual(other, Assert.ContainsSingle(pending.Single(a => a.ApplicantName == applicant).SameNumberApplicants));
    }

    [When(@"""(.*)"" approves the application")]
    public async Task WhenApproves(string actor) =>
        state.Application = await driver.TrySend(actor, new ApproveIntermediaryApplicationCommand(state.Application!.Id, null)) ?? state.Application;

    [When(@"""(.*)"" rejects the application because ""(.*)""")]
    public async Task WhenRejects(string actor, string note) =>
        state.Application = await driver.TrySend(actor, new RejectIntermediaryApplicationCommand(state.Application!.Id, note)) ?? state.Application;

    [Then(@"the application is ""(.*)""")]
    public void ThenStatus(string status)
    {
        Assert.IsNull(driver.LastError, driver.LastError?.Message);
        Assert.AreEqual(Enum.Parse<IntermediaryApplicationStatus>(status), state.Application!.Status);
    }

    [Then(@"""(.*)"" has been granted the ""(.*)"" role in the identity provider")]
    public void ThenRoleGranted(string actor, string role) =>
        Assert.Contains((driver.Actor(actor).Id, role), driver.IdentityProvider.AssignedRoles);

    [Then("no role has been granted in the identity provider")]
    public void ThenNoRoleGranted() => Assert.IsEmpty(driver.IdentityProvider.AssignedRoles);

    private static SubmitIntermediaryApplicationCommand Apply(string kind, string organization, string? number = "0403170701", bool charterAccepted = true) =>
        new(Enum.Parse<IntermediaryKind>(kind), organization, number, "We distribute meals every day.", charterAccepted);
}
