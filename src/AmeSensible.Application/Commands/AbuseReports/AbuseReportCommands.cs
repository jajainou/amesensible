using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.AbuseReports;

/// <summary>A Sensitive Soul reports an abuse about either an offer or a distribution point.</summary>
public sealed record ReportAbuseCommand(long? OfferId, long? DistributionPointId, AbuseReason Reason, string Description) : IRequest;

/// <summary>An administrator confirms or dismisses a report.</summary>
public sealed record ReviewAbuseReportCommand(long Id, bool Upheld, string? Note) : IRequest<AbuseReportDto>;

public sealed class AbuseReportCommandsHandler(
    IAbuseReportRepository abuseReportRepository,
    IOfferRepository offerRepository,
    IDistributionPointRepository distributionPointRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ReportAbuseCommand>,
      IRequestHandler<ReviewAbuseReportCommand, AbuseReportDto>
{
    public async Task Handle(ReportAbuseCommand request, CancellationToken cancellationToken)
    {
        var reporter = currentUser.AsSensitiveSoul();
        if (await abuseReportRepository.HasPendingAsync(reporter.Id, request.OfferId, request.DistributionPointId, cancellationToken))
            throw new ConflictException("abuse-report.already-reported", "You already reported this.");

        abuseReportRepository.Add(await Create(request, reporter, cancellationToken));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<AbuseReportDto> Handle(ReviewAbuseReportCommand request, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();
        var report = await abuseReportRepository.GetRequiredAsync(request.Id, cancellationToken);

        report.Review(currentUser.AsSensitiveSoul(), request.Upheld, request.Note, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return AbuseReportDto.From(report);
    }

    private async Task<AbuseReport> Create(ReportAbuseCommand request, SensitiveSoul reporter, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (request.OfferId is { } offerId)
        {
            var offer = await offerRepository.GetRequiredAsync(offerId, cancellationToken);
            if (!offer.IsVisibleTo(reporter.Id) && !currentUser.IsAdmin())
                throw new NotFoundException(nameof(Offer), offerId);
            return AbuseReport.About(offer, reporter, request.Reason, request.Description, now);
        }

        var point = await distributionPointRepository.GetRequiredAsync(request.DistributionPointId!.Value, cancellationToken);
        return AbuseReport.About(point, reporter, request.Reason, request.Description, now);
    }
}
