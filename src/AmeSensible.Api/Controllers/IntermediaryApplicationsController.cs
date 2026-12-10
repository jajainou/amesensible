using AmeSensible.Api.Authorization;
using AmeSensible.Application.Commands.Intermediaries;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.Intermediaries;
using AmeSensible.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AmeSensible.Api.Controllers;

/// <summary>Applications to become an intermediary (INT), reviewed by administrators.</summary>
[ApiController]
[Authorize]
[Route("api/intermediary-applications")]
public sealed class IntermediaryApplicationsController(ISender sender) : ControllerBase
{
    [HttpGet("mine")]
    public Task<IReadOnlyList<IntermediaryApplicationDto>> Mine(CancellationToken cancellationToken) =>
        sender.Send(new GetMyIntermediaryApplicationsQuery(), cancellationToken);

    [HttpPost]
    public Task<IntermediaryApplicationDto> Submit([FromBody] SubmitIntermediaryApplicationCommand command, CancellationToken cancellationToken) =>
        sender.Send(command, cancellationToken);

    [HttpGet]
    [Authorize(Policy = Policies.Admin)]
    public Task<IReadOnlyList<IntermediaryApplicationDto>> List(
        [FromQuery] IntermediaryApplicationStatus status = IntermediaryApplicationStatus.Pending,
        CancellationToken cancellationToken = default) =>
        sender.Send(new GetIntermediaryApplicationsQuery(status), cancellationToken);

    [HttpPost("{id:long}/approve")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IntermediaryApplicationDto> Approve(long id, [FromBody] ReviewInput review, CancellationToken cancellationToken) =>
        sender.Send(new ApproveIntermediaryApplicationCommand(id, review.Note), cancellationToken);

    [HttpPost("{id:long}/reject")]
    [Authorize(Policy = Policies.Admin)]
    public Task<IntermediaryApplicationDto> Reject(long id, [FromBody] ReviewInput review, CancellationToken cancellationToken) =>
        sender.Send(new RejectIntermediaryApplicationCommand(id, review.Note ?? ""), cancellationToken);

    public sealed record ReviewInput(string? Note);
}
