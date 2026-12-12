using AmeSensible.Api.Authorization;
using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.Intermediaries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AmeSensible.Api.Controllers;

/// <summary>Standing of the intermediaries (INT): allowance of donations and suspension.</summary>
[ApiController]
[Authorize]
[Route("api/intermediaries")]
public sealed class IntermediariesController(ISender sender) : ControllerBase
{
    [HttpGet("me")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<IntermediaryStandingDto> Me(CancellationToken cancellationToken) =>
        sender.Send(new GetMyIntermediaryStandingQuery(), cancellationToken);

    [HttpPost("me/accept-charter")]
    [Authorize(Policy = Policies.Intermediary)]
    public Task<IntermediaryStandingDto> AcceptCharter(CancellationToken cancellationToken) =>
        sender.Send(new AcceptCharterCommand(), cancellationToken);

    [HttpGet]
    [Authorize(Policy = Policies.Admin)]
    public Task<IReadOnlyList<IntermediaryOverviewDto>> List(CancellationToken cancellationToken) =>
        sender.Send(new GetIntermediariesQuery(), cancellationToken);

    [HttpPost("{userId}/suspend")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IntermediaryStandingDto> Suspend(string userId, [FromBody] SuspensionInput input, CancellationToken cancellationToken) =>
        sender.Send(new SuspendIntermediaryCommand(userId, input.Reason ?? ""), cancellationToken);

    [HttpPost("{userId}/reinstate")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IntermediaryStandingDto> Reinstate(string userId, CancellationToken cancellationToken) =>
        sender.Send(new ReinstateIntermediaryCommand(userId), cancellationToken);

    /// <summary>Sets the allowance, or goes back to the progressive one when null.</summary>
    [HttpPut("{userId}/allowance")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IntermediaryStandingDto> SetAllowance(string userId, [FromBody] AllowanceInput input, CancellationToken cancellationToken) =>
        sender.Send(new SetIntermediaryAllowanceCommand(userId, input.Allowance), cancellationToken);

    public sealed record SuspensionInput(string? Reason);

    public sealed record AllowanceInput(int? Allowance);
}
