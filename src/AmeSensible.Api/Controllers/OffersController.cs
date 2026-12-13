using AmeSensible.Api.Authorization;
using AmeSensible.Application.Commands.Offers;
using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.Offers;
using AmeSensible.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AmeSensible.Api.Controllers;

/// <summary>Donations published by Sensitive Souls and redistributed by intermediaries.</summary>
[ApiController]
[Authorize]
[Route("api/offers")]
public sealed class OffersController(ISender sender) : ControllerBase
{
    [HttpGet("nearby")]
    public Task<IReadOnlyList<OfferDto>> Nearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] int distanceInMeters = SearchLimits.DefaultDistanceInMeters,
        [FromQuery] HelpCategory? category = null,
        CancellationToken cancellationToken = default) =>
        sender.Send(new SearchOffersNearbyQuery(latitude, longitude, distanceInMeters, category), cancellationToken);

    [HttpGet("mine")]
    public Task<IReadOnlyList<OfferDto>> Mine(CancellationToken cancellationToken) =>
        sender.Send(new GetMyOffersQuery(), cancellationToken);

    [HttpGet("{id:long}")]
    public Task<OfferDto> Get(long id, CancellationToken cancellationToken) =>
        sender.Send(new GetOfferQuery(id), cancellationToken);

    [HttpPost]
    [EnableRateLimiting(RateLimits.Publish)]
    public Task<OfferDto> Publish([FromBody] PublishOfferCommand command, CancellationToken cancellationToken) =>
        sender.Send(command, cancellationToken);

    [HttpPost("{id:long}/reserve")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<OfferDto> Reserve(long id, CancellationToken cancellationToken) =>
        sender.Send(new ReserveOfferCommand(id), cancellationToken);

    [HttpPost("{id:long}/cancel-reservation")]
    public Task<OfferDto> CancelReservation(long id, CancellationToken cancellationToken) =>
        sender.Send(new CancelOfferReservationCommand(id), cancellationToken);

    [HttpPost("{id:long}/hand-over")]
    [EnableRateLimiting(RateLimits.HandOver)]
    public Task<OfferDto> HandOver(long id, [FromBody] HandOverInput input, CancellationToken cancellationToken) =>
        sender.Send(new HandOverOfferCommand(id, input.Code ?? ""), cancellationToken);

    [HttpPost("{id:long}/republish")]
    public Task<OfferDto> Republish(long id, [FromBody] PositionInput position, CancellationToken cancellationToken) =>
        sender.Send(new RepublishOfferCommand(id, position.Latitude, position.Longitude), cancellationToken);

    [HttpPost("{id:long}/withdraw")]
    public Task<OfferDto> Withdraw(long id, CancellationToken cancellationToken) =>
        sender.Send(new WithdrawOfferCommand(id), cancellationToken);

    /// <summary>Gives the offer to a Soul In Need to fulfil one of its needs.</summary>
    [HttpPost("{id:long}/distribute")]
    public Task<OfferDto> Distribute(long id, [FromBody] DistributeInput input, CancellationToken cancellationToken) =>
        sender.Send(new DistributeOfferCommand(id, input.SoulInNeedId, input.NeedId), cancellationToken);

    /// <summary>Gives the offer through one of the distribution points of the current user.</summary>
    [HttpPost("{id:long}/distribute-at-point")]
    public Task<OfferDto> DistributeAtPoint(long id, [FromBody] DistributeAtPointInput input, CancellationToken cancellationToken) =>
        sender.Send(new DistributeOfferAtPointCommand(id, input.DistributionPointId), cancellationToken);

    /// <summary>The offer received could not be distributed (expired, damaged…).</summary>
    [HttpPost("{id:long}/declare-lost")]
    public Task<OfferDto> DeclareLost(long id, [FromBody] LossInput input, CancellationToken cancellationToken) =>
        sender.Send(new DeclareOfferLostCommand(id, input.Reason, input.Note), cancellationToken);

    /// <summary>Souls In Need around a position with a pending need matching the offer.</summary>
    [HttpGet("{id:long}/matching-needs")]
    public Task<IReadOnlyList<SoulInNeedDto>> MatchingNeeds(
        long id,
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] int distanceInMeters = SearchLimits.DefaultDistanceInMeters,
        CancellationToken cancellationToken = default) =>
        sender.Send(new GetMatchingNeedsForOfferQuery(id, latitude, longitude, distanceInMeters), cancellationToken);

    public sealed record HandOverInput(string? Code);

    public sealed record PositionInput(double Latitude, double Longitude);

    public sealed record DistributeInput(long SoulInNeedId, long NeedId);

    public sealed record DistributeAtPointInput(long DistributionPointId);

    public sealed record LossInput(OfferLossReason Reason, string? Note);
}
