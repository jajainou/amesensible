using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.AbuseReports;

/// <summary>Administrators list the abuse reports by status, the oldest first.</summary>
public sealed record GetAbuseReportsQuery(AbuseReportStatus Status) : IRequest<IReadOnlyList<AbuseReportDto>>;

public sealed class GetAbuseReportsHandler(IAbuseReportRepository repository, ICurrentUser currentUser)
    : IRequestHandler<GetAbuseReportsQuery, IReadOnlyList<AbuseReportDto>>
{
    public async Task<IReadOnlyList<AbuseReportDto>> Handle(GetAbuseReportsQuery request, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();
        // An administrator who is reported must not learn it here, nor who reported.
        var me = currentUser.AsSensitiveSoul();
        return (await repository.GetByStatusAsync(request.Status, cancellationToken))
            .Where(r => !r.Subject.Is(me.Id))
            .Select(AbuseReportDto.From)
            .ToArray();
    }
}
