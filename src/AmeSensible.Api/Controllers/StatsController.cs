using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.Stats;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace AmeSensible.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/stats")]
public sealed class StatsController(ISender sender) : ControllerBase
{
    /// <summary>Public impact figures of the network.</summary>
    [HttpGet]
    [OutputCache(Duration = 60)]
    public Task<ImpactStatsDto> Get(CancellationToken cancellationToken) =>
        sender.Send(new GetImpactStatsQuery(), cancellationToken);
}
