using AmeSensible.Api.Authorization;
using AmeSensible.Application.Commands.SoulsInNeed;
using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.SoulsInNeed;
using AmeSensible.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AmeSensible.Api.Controllers;

/// <summary>AB — Souls In Need reported by Sensitive Souls, and their needs.</summary>
[ApiController]
[Authorize]
[Route("api/souls-in-need")]
public sealed class SoulsInNeedController(ISender sender, ILogger<SoulsInNeedController> logger) : ControllerBase
{
    /// <summary>Lists the active Souls In Need around a position (blurred positions).</summary>
    [HttpGet("nearby")]
    public Task<IReadOnlyList<SoulInNeedDto>> Nearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] int distanceInMeters = SearchLimits.DefaultDistanceInMeters,
        [FromQuery] HelpCategory? category = null,
        CancellationToken cancellationToken = default) =>
        sender.Send(new SearchSoulsInNeedNearbyQuery(latitude, longitude, distanceInMeters, category), cancellationToken);

    /// <summary>The Souls In Need I reported or I am helping.</summary>
    [HttpGet("mine")]
    public Task<IReadOnlyList<SoulInNeedDto>> Mine(CancellationToken cancellationToken) =>
        sender.Send(new GetMySoulsInNeedQuery(), cancellationToken);

    [HttpGet("{id:long}")]
    public Task<SoulInNeedDto> Get(long id, CancellationToken cancellationToken) =>
        sender.Send(new GetSoulInNeedQuery(id), cancellationToken);

    /// <summary>
    /// Reports a Soul In Need. When one is already known at this position and <c>confirmNew</c> is false,
    /// nothing is created and the existing ones are returned (<c>created = false</c>).
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(RateLimits.Publish)]
    public Task<ReportSoulInNeedResult> Report([FromBody] ReportSoulInNeedCommand command, CancellationToken cancellationToken) =>
        sender.Send(command, cancellationToken);

    [HttpPost("{id:long}/confirm-presence")]
    public Task<SoulInNeedDto> ConfirmPresence(long id, CancellationToken cancellationToken) =>
        sender.Send(new ConfirmPresenceCommand(id), cancellationToken);

    [HttpPost("{id:long}/close")]
    public Task<SoulInNeedDto> Close(long id, CancellationToken cancellationToken) =>
        sender.Send(new CloseSoulInNeedCommand(id), cancellationToken);

    /// <summary>I did not find the Soul In Need at the reported place.</summary>
    [HttpPost("{id:long}/report-absence")]
    public Task<SoulInNeedDto> ReportAbsence(long id, CancellationToken cancellationToken) =>
        sender.Send(new ReportAbsenceCommand(id), cancellationToken);

    /// <summary>The Soul In Need moved (reporter, helper or moderator only).</summary>
    [HttpPost("{id:long}/move")]
    public Task<SoulInNeedDto> Move(long id, [FromBody] PositionInput position, CancellationToken cancellationToken) =>
        sender.Send(new MoveSoulInNeedCommand(id, position.Latitude, position.Longitude), cancellationToken);

    [HttpPost("{id:long}/needs")]
    [EnableRateLimiting(RateLimits.Publish)]
    public Task<SoulInNeedDto> AddNeed(long id, [FromBody] NeedInput need, CancellationToken cancellationToken) =>
        sender.Send(new AddNeedCommand(id, need.Category, need.Description, need.IsUrgent), cancellationToken);

    /// <summary>Takes charge of a need for a limited time; taking charge again extends the commitment.</summary>
    [HttpPost("{id:long}/needs/{needId:long}/take-charge")]
    [EnableRateLimiting(RateLimits.TakeCharge)]
    public async Task<SoulInNeedDto> TakeCharge(long id, long needId, CancellationToken cancellationToken)
    {
        var soulInNeed = await sender.Send(new TakeChargeOfNeedCommand(id, needId), cancellationToken);
        // Audit: keeps track of who got an exact position, even when the need is released afterwards.
        logger.LogInformation("Exact position of Soul In Need {SoulInNeedId} disclosed to user {UserId}.", id, User.FindFirst("sub")?.Value);
        return soulInNeed;
    }

    [HttpPost("{id:long}/needs/{needId:long}/release")]
    public Task<SoulInNeedDto> Release(long id, long needId, CancellationToken cancellationToken) =>
        sender.Send(new ReleaseNeedCommand(id, needId), cancellationToken);

    [HttpPost("{id:long}/needs/{needId:long}/fulfil")]
    public Task<SoulInNeedDto> Fulfil(long id, long needId, CancellationToken cancellationToken) =>
        sender.Send(new FulfilNeedCommand(id, needId), cancellationToken);

    [HttpPost("{id:long}/needs/{needId:long}/cancel")]
    public Task<SoulInNeedDto> Cancel(long id, long needId, CancellationToken cancellationToken) =>
        sender.Send(new CancelNeedCommand(id, needId), cancellationToken);

    /// <summary>Offers that could fulfil this need (nearby available offers + my stock).</summary>
    [HttpGet("{id:long}/needs/{needId:long}/matching-offers")]
    public Task<IReadOnlyList<OfferDto>> MatchingOffers(
        long id,
        long needId,
        [FromQuery] int distanceInMeters = SearchLimits.DefaultDistanceInMeters,
        CancellationToken cancellationToken = default) =>
        sender.Send(new GetMatchingOffersForNeedQuery(id, needId, distanceInMeters), cancellationToken);

    public sealed record PositionInput(double Latitude, double Longitude);
}
