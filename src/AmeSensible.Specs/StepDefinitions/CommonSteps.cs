using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Application.Common;
using AmeSensible.Domain.Exceptions;
using AmeSensible.Specs.Support;
using FluentValidation;
using Reqnroll;

namespace AmeSensible.Specs.StepDefinitions;

[Binding]
public sealed class CommonSteps(AppDriver driver)
{
    [Given("the Sensitive Soul {string}")]
    public void GivenTheSensitiveSoul(string name) => driver.Register(name, TestRoles.SensitiveSoul);

    [Given("the intermediary {string}")]
    public Task GivenTheIntermediary(string name)
    {
        driver.Register(name, TestRoles.Intermediary);
        return driver.Send(name, new AcceptCharterCommand());
    }

    [Given("the intermediary {string} who has not accepted the charter")]
    public void GivenTheIntermediaryWithoutCharter(string name) => driver.Register(name, TestRoles.Intermediary);

    [Given("the administrator {string}")]
    public void GivenTheAdministrator(string name) => driver.Register(name, TestRoles.Admin);

    [Given(@"(\d+) days have passed")]
    public void GivenDaysHavePassed(int days) => driver.Clock.Advance(TimeSpan.FromDays(days));

    [Then("the request is accepted")]
    public void ThenAccepted() => Assert.IsNull(driver.LastError, driver.LastError?.Message);

    [Then("the request is rejected as invalid")]
    public void ThenRejectedAsInvalid() => AssertError<ValidationException>();

    [Then("the request is rejected as forbidden")]
    public void ThenRejectedAsForbidden()
    {
        Assert.IsNotNull(driver.LastError, "The request should have failed.");
        Assert.IsTrue(driver.LastError is ForbiddenAccessException or DomainForbiddenException,
            $"Expected a forbidden error but got {driver.LastError.GetType().Name}: {driver.LastError.Message}");
    }

    [Then("the request is rejected as a conflict")]
    public void ThenRejectedAsConflict() => AssertError<ConflictException>();

    [Then("the request is rejected as not found")]
    public void ThenRejectedAsNotFound() => AssertError<NotFoundException>();

    [Then("the request is rejected by a business rule")]
    public void ThenRejectedByABusinessRule()
    {
        AssertError<DomainException>();
        Assert.IsNotInstanceOfType<DomainForbiddenException>(driver.LastError);
    }

    private void AssertError<T>() where T : Exception
    {
        Assert.IsNotNull(driver.LastError, "The request should have failed.");
        Assert.IsInstanceOfType<T>(driver.LastError,
            $"Expected {typeof(T).Name} but got {driver.LastError.GetType().Name}: {driver.LastError.Message}");
    }
}
