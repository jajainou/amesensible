using AmeSensible.Api.Authorization;
using AmeSensible.Application.Commands.AbuseReports;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.Queries.AbuseReports;
using AmeSensible.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AmeSensible.Api.Controllers;

/// <summary>Abuses (resale, fake distribution…) reported by the members, examined by administrators.</summary>
[ApiController]
[Authorize]
[Route("api/abuse-reports")]
public sealed class AbuseReportsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(RateLimits.Publish)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Report([FromBody] ReportAbuseCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = Policies.Admin)]
    public Task<IReadOnlyList<AbuseReportDto>> List(
        [FromQuery] AbuseReportStatus status = AbuseReportStatus.Pending,
        CancellationToken cancellationToken = default) =>
        sender.Send(new GetAbuseReportsQuery(status), cancellationToken);

    [HttpPost("{id:long}/review")]
    [Authorize(Policy = Policies.Admin)]
    public Task<AbuseReportDto> Review(long id, [FromBody] ReviewInput input, CancellationToken cancellationToken) =>
        sender.Send(new ReviewAbuseReportCommand(id, input.Upheld, input.Note), cancellationToken);

    public sealed record ReviewInput(bool Upheld, string? Note);
}
