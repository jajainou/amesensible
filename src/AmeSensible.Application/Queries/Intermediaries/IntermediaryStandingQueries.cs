using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.Intermediaries;

/// <summary>The allowance of the current INT, and whether it is suspended.</summary>
public sealed record GetMyIntermediaryStandingQuery : IRequest<IntermediaryStandingDto>;

/// <summary>Administrators list the intermediaries with what they did with the donations.</summary>
public sealed record GetIntermediariesQuery : IRequest<IReadOnlyList<IntermediaryOverviewDto>>;

public sealed class IntermediaryStandingQueriesHandler(
    IIntermediaryStandingRepository standingRepository,
    IIntermediaryApplicationRepository applicationRepository,
    IOfferRepository offerRepository,
    IAbuseReportRepository abuseReportRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<GetMyIntermediaryStandingQuery, IntermediaryStandingDto>,
      IRequestHandler<GetIntermediariesQuery, IReadOnlyList<IntermediaryOverviewDto>>
{
    public async Task<IntermediaryStandingDto> Handle(GetMyIntermediaryStandingQuery request, CancellationToken cancellationToken)
    {
        currentUser.EnsureIntermediary();
        var me = currentUser.AsSensitiveSoul();
        var standing = await standingRepository.GetByUserAsync(me.Id, cancellationToken) ?? IntermediaryStanding.For(me);
        return IntermediaryStandingDto.From(standing, await offerRepository.GetActivityAsync(me.Id, timeProvider.GetUtcNow(), cancellationToken));
    }

    public async Task<IReadOnlyList<IntermediaryOverviewDto>> Handle(GetIntermediariesQuery request, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();

        // An INT has no standing until its first reservation: the approved applicants complete the list.
        var standings = await standingRepository.GetAllAsync(cancellationToken);
        var approved = await applicationRepository.GetByStatusAsync(IntermediaryApplicationStatus.Approved, cancellationToken);
        var all = standings
            .Concat(approved.Select(a => IntermediaryStanding.For(a.Applicant)))
            .DistinctBy(s => s.Intermediary.Id)
            .ToArray();

        var ids = all.Select(s => s.Intermediary.Id).ToArray();
        var activities = await offerRepository.GetActivityAsync(ids, timeProvider.GetUtcNow(), cancellationToken);
        // An administrator who is reported must not learn it here.
        var me = currentUser.AsSensitiveSoul();
        var reports = await abuseReportRepository.CountNotDismissedAsync(ids.Where(id => !me.Is(id)).ToArray(), cancellationToken);
        return all
            .Select(s => IntermediaryOverviewDto.From(
                s,
                activities.GetValueOrDefault(s.Intermediary.Id, IntermediaryActivity.None),
                reports.GetValueOrDefault(s.Intermediary.Id)))
            // Those to check first: a suspended intermediary has already been dealt with.
            .OrderByDescending(s => s.IsSuspended ? 0 : s.Alerts.Count)
            .ThenByDescending(s => s.IsSuspended)
            .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
