using AmeSensible.Application.Commands.Offers;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.Offers;
using AmeSensible.Application.Queries.SoulsInNeed;
using AmeSensible.Domain.ValueObjects;
using AmeSensible.Specs.Support;
using Reqnroll;

namespace AmeSensible.Specs.StepDefinitions;

[Binding]
public sealed class OfferSteps(AppDriver driver, ScenarioState state)
{
    private const string Number = @"(-?[\d.]+)";

    private readonly Dictionary<string, (double Latitude, double Longitude)> _pickupPositions = new(StringComparer.OrdinalIgnoreCase);

    [Given(@"""(.*)"" published the ""(.*)"" offer ""(.*)"" at latitude " + Number + " and longitude " + Number)]
    public async Task GivenPublished(string actor, string category, string title, double latitude, double longitude)
    {
        state.Offers[title] = await driver.Send(actor,
            new PublishOfferCommand(Enum.Parse<HelpCategory>(category), title, null, latitude, longitude));
        _pickupPositions[title] = (latitude, longitude);
    }

    [When(@"""(.*)"" reserves the offer ""(.*)""")]
    [Given(@"""(.*)"" reserves the offer ""(.*)""")]
    public Task WhenReserves(string actor, string title) => TryAct(actor, title, new ReserveOfferCommand(Offer(title).Id));

    [When(@"""(.*)"" hands the offer ""(.*)"" over")]
    public Task WhenHandsOver(string actor, string title) => 
        // The code given by the intermediary who reserved the offer.
        TryAct(actor, title, new HandOverOfferCommand(Offer(title).Id, Offer(title).HandoverCode ?? "000000"));

    [When(@"""(.*)"" hands the offer ""(.*)"" over with a wrong code")]
    public Task WhenHandsOverWithWrongCode(string actor, string title)
    {
        var wrong = Offer(title).HandoverCode == "123456" ? "654321" : "123456";
        return TryAct(actor, title, new HandOverOfferCommand(Offer(title).Id, wrong));
    }

    [Then(@"only ""(.*)"" sees the handover code of the offer ""(.*)"", not ""(.*)""")]
    public async Task ThenOnlySeesCode(string intermediary, string title, string other)
    {
        var id = Offer(title).Id;
        Assert.MatchesRegex(@"^\d{6}$", (await driver.Send(intermediary, new GetOfferQuery(id))).HandoverCode);
        Assert.IsNull((await driver.Send(other, new GetOfferQuery(id))).HandoverCode);
        Assert.IsNull((await driver.Send(AppDriver.Moderator, new GetOfferQuery(id))).HandoverCode);
    }

    [Given(@"""(.*)"" collected the offer ""(.*)""")]
    public async Task GivenCollected(string intermediary, string title)
    {
        var holder = Offer(title).HolderName;
        state.Offers[title] = await driver.Send(intermediary, new ReserveOfferCommand(Offer(title).Id));
        state.Offers[title] = await driver.Send(holder, new HandOverOfferCommand(Offer(title).Id, Offer(title).HandoverCode!));
    }

    [When(@"""(.*)"" republishes the offer ""(.*)"" at latitude " + Number + " and longitude " + Number)]
    [Given(@"""(.*)"" republishes the offer ""(.*)"" at latitude " + Number + " and longitude " + Number)]
    public async Task WhenRepublishes(string actor, string title, double latitude, double longitude)
    {
        state.Offers[title] = await driver.Send(actor, new RepublishOfferCommand(Offer(title).Id, latitude, longitude));
        _pickupPositions[title] = (latitude, longitude);
    }

    [When(@"""(.*)"" distributes the offer ""(.*)"" to the ""(.*)"" need")]
    public Task WhenDistributes(string actor, string title, string category) =>
        TryAct(actor, title, new DistributeOfferCommand(Offer(title).Id, state.SoulInNeed!.Id, state.NeedId(category)));

    [Then(@"the offer ""(.*)"" is ""([A-Za-z]+)""")]
    public async Task ThenStatus(string title, string status)
    {
        Assert.IsNull(driver.LastError, driver.LastError?.Message);
        Assert.AreEqual(Enum.Parse<OfferStatus>(status), (await Reload(title)).Status);
    }

    [Then(@"the offer ""(.*)"" is ""(.*)"" at ""(.*)""")]
    public async Task ThenStatusAt(string title, string status, string holder)
    {
        var offer = await Reload(title);
        Assert.AreEqual(Enum.Parse<OfferStatus>(status), offer.Status);
        Assert.AreEqual(holder, offer.HolderName);
    }

    [Then(@"the offer ""(.*)"" went through ""(.*)""")]
    public async Task ThenWentThrough(string title, string chain)
    {
        // The chain of handovers is only disclosed to the people involved: read it as the current holder.
        var holder = (await Reload(title)).HolderName;
        var offer = await driver.Send(holder, new GetOfferQuery(Offer(title).Id));

        var actual = offer.Handovers.Select(h => h.From).Append(offer.Handovers.Last().To);
        Assert.AreEqual(chain, string.Join(" > ", actual));
    }

    [Then(@"""(.*)"" sees the exact pickup position of the offer ""(.*)""")]
    public async Task ThenSeesExactPickup(string actor, string title)
    {
        var offer = await driver.Send(actor, new GetOfferQuery(Offer(title).Id));
        Assert.IsTrue(offer.IsExactPosition);
        Assert.AreEqual(_pickupPositions[title].Latitude, offer.Latitude!.Value, 1e-9);
        Assert.AreEqual(_pickupPositions[title].Longitude, offer.Longitude!.Value, 1e-9);
    }

    [When(@"""(.*)"" looks for offers matching the ""(.*)"" need within (\d+) meters")]
    public async Task WhenLooksForMatchingOffers(string actor, string category, int distance) =>
        state.OffersFound = await driver.Send(actor, new GetMatchingOffersForNeedQuery(state.SoulInNeed!.Id, state.NeedId(category), distance));

    [Then(@"the offer ""(.*)"" is suggested")]
    public void ThenSuggested(string title) =>
        Assert.IsTrue(state.OffersFound.Any(o => o.Id == Offer(title).Id), $"Offer {title} was not suggested.");

    private OfferDto Offer(string title) =>
        state.Offers.TryGetValue(title, out var offer) ? offer : throw new InvalidOperationException($"Unknown offer {title}");

    private Task<OfferDto> Reload(string title) => driver.Send(AppDriver.Moderator, new GetOfferQuery(Offer(title).Id));

    private async Task TryAct(string actor, string title, MediatR.IRequest<OfferDto> command)
    {
        var result = await driver.TrySend(actor, command);
        if (result is not null)
            state.Offers[title] = result;
    }
}
