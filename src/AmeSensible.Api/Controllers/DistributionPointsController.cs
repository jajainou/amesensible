using AmeSensible.Api.Authorization;
using AmeSensible.Application.Commands.DistributionPoints;
using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.DistributionPoints;
using AmeSensible.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AmeSensible.Api.Controllers;

/// <summary>PDD — distribution points. Public reading (an AB has no account), managed by intermediaries.</summary>
[ApiController]
[Route("api/distribution-points")]
public sealed class DistributionPointsController(ISender sender) : ControllerBase
{
    [HttpGet("nearby")]
    [AllowAnonymous]
    public Task<IReadOnlyList<DistributionPointDto>> Nearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] int distanceInMeters = SearchLimits.DefaultDistanceInMeters,
        [FromQuery] HelpCategory? category = null,
        CancellationToken cancellationToken = default) =>
        sender.Send(new SearchDistributionPointsNearbyQuery(latitude, longitude, distanceInMeters, category), cancellationToken);

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public Task<DistributionPointDto> Get(long id, CancellationToken cancellationToken) =>
        sender.Send(new GetDistributionPointQuery(id), cancellationToken);

    [HttpGet("mine")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<IReadOnlyList<DistributionPointDto>> Mine(CancellationToken cancellationToken) =>
        sender.Send(new GetMyDistributionPointsQuery(), cancellationToken);

    [HttpPost]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<DistributionPointDto> Create([FromBody] DistributionPointInput point, CancellationToken cancellationToken) =>
        sender.Send(new CreateDistributionPointCommand(point), cancellationToken);

    [HttpPut("{id:long}")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<DistributionPointDto> Update(long id, [FromBody] DistributionPointInput point, CancellationToken cancellationToken) =>
        sender.Send(new UpdateDistributionPointCommand(id, point), cancellationToken);

    [HttpPost("{id:long}/activate")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<DistributionPointDto> Activate(long id, CancellationToken cancellationToken) =>
        sender.Send(new SetDistributionPointActiveCommand(id, true), cancellationToken);

    [HttpPost("{id:long}/deactivate")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<DistributionPointDto> Deactivate(long id, CancellationToken cancellationToken) =>
        sender.Send(new SetDistributionPointActiveCommand(id, false), cancellationToken);
}
