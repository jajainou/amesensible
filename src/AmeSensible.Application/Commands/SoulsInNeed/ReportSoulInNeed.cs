using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.SoulsInNeed;

/// <summary>
/// A Sensitive Soul reports a Soul In Need at a position, with its needs.
/// Unless <see cref="ConfirmNew"/> is set, the Souls In Need already reported at this position are returned
/// instead, so that the user can add needs to an existing report rather than creating a duplicate.
/// </summary>
public sealed record ReportSoulInNeedCommand(
    double Latitude,
    double Longitude,
    string? Description,
    IReadOnlyList<NeedInput> Needs,
    bool ConfirmNew = false) : IRequest<ReportSoulInNeedResult>;

public sealed class ReportSoulInNeedHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ReportSoulInNeedCommand, ReportSoulInNeedResult>
{
    public async Task<ReportSoulInNeedResult> Handle(ReportSoulInNeedCommand request, CancellationToken cancellationToken)
    {
        var reporter = currentUser.AsSensitiveSoul();
        var position = new GpsCoordinate(request.Latitude, request.Longitude);

        if (!request.ConfirmNew)
        {
            var existing = await soulInNeedRepository.GetActiveNearExactPositionAsync(
                position, SoulInNeed.DuplicateDetectionRadiusInMeters, cancellationToken);
            if (existing.Count > 0)
                return new ReportSoulInNeedResult(false, existing.Select(s => SoulInNeedDto.From(s, reporter.Id, position)).ToArray());
        }

        var soulInNeed = SoulInNeed.Report(
            position,
            request.Description,
            reporter,
            request.Needs.Select(n => (n.Category, n.Description, n.IsUrgent)),
            timeProvider.GetUtcNow());

        soulInNeedRepository.Add(soulInNeed);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ReportSoulInNeedResult(true, [SoulInNeedDto.From(soulInNeed, reporter.Id)]);
    }
}
