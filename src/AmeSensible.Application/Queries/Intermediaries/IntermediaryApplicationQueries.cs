using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Queries.Intermediaries;

public sealed record GetMyIntermediaryApplicationsQuery : IRequest<IReadOnlyList<IntermediaryApplicationDto>>;

/// <summary>Administrators list the applications by status.</summary>
public sealed record GetIntermediaryApplicationsQuery(IntermediaryApplicationStatus Status) : IRequest<IReadOnlyList<IntermediaryApplicationDto>>;

public sealed class IntermediaryApplicationQueriesHandler(IIntermediaryApplicationRepository repository, ICurrentUser currentUser)
    : IRequestHandler<GetMyIntermediaryApplicationsQuery, IReadOnlyList<IntermediaryApplicationDto>>,
      IRequestHandler<GetIntermediaryApplicationsQuery, IReadOnlyList<IntermediaryApplicationDto>>
{
    public async Task<IReadOnlyList<IntermediaryApplicationDto>> Handle(GetMyIntermediaryApplicationsQuery request, CancellationToken cancellationToken)
    {
        var applicant = currentUser.AsSensitiveSoul();
        var applications = await repository.GetByApplicantAsync(applicant.Id, cancellationToken);
        return applications.OrderByDescending(a => a.SubmittedAt).Select(a => IntermediaryApplicationDto.From(a)).ToArray();
    }

    public async Task<IReadOnlyList<IntermediaryApplicationDto>> Handle(GetIntermediaryApplicationsQuery request, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();
        var applications = await repository.GetByStatusAsync(request.Status, cancellationToken);

        // The same number used by several people: an identity borrowed, or a suspended intermediary coming back.
        var numbers = applications.Select(a => a.RegistrationNumber).OfType<string>().Distinct().ToArray();
        var sameNumber = (await repository.GetByRegistrationNumbersAsync(numbers, cancellationToken)).ToLookup(a => a.RegistrationNumber);
        return applications
            .OrderBy(a => a.SubmittedAt)
            .Select(a => IntermediaryApplicationDto.From(
                a,
                a.RegistrationNumber is null
                    ? []
                    : sameNumber[a.RegistrationNumber]
                        .Where(other => !other.Applicant.Is(a.Applicant.Id))
                        .Select(other => other.Applicant.DisplayName)
                        .Distinct()
                        .ToArray()))
            .ToArray();
    }
}
