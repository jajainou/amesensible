using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.Intermediaries;

/// <summary>A Sensitive Soul applies to become an INT.</summary>
public sealed record SubmitIntermediaryApplicationCommand(IntermediaryKind Kind, string OrganizationName, string? RegistrationNumber, string Motivation, bool CharterAccepted)
    : IRequest<IntermediaryApplicationDto>;

/// <summary>An administrator approves an application: the intermediary role is granted in the IDP.</summary>
public sealed record ApproveIntermediaryApplicationCommand(long Id, string? Note) : IRequest<IntermediaryApplicationDto>;

/// <summary>An administrator rejects an application.</summary>
public sealed record RejectIntermediaryApplicationCommand(long Id, string Note) : IRequest<IntermediaryApplicationDto>;

public sealed class IntermediaryApplicationCommandsHandler(
    IIntermediaryApplicationRepository repository,
    IIntermediaryStandingRepository standingRepository,
    IIdentityProviderAdmin identityProviderAdmin,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<SubmitIntermediaryApplicationCommand, IntermediaryApplicationDto>,
      IRequestHandler<ApproveIntermediaryApplicationCommand, IntermediaryApplicationDto>,
      IRequestHandler<RejectIntermediaryApplicationCommand, IntermediaryApplicationDto>
{
    public async Task<IntermediaryApplicationDto> Handle(SubmitIntermediaryApplicationCommand request, CancellationToken cancellationToken)
    {
        var applicant = currentUser.AsSensitiveSoul();
        if (currentUser.IsInRole(Roles.Intermediary))
            throw new ConflictException("intermediary-application.already-intermediary", "You already are an intermediary.");

        var previous = await repository.GetByApplicantAsync(applicant.Id, cancellationToken);
        if (previous.Any(a => a.Status == IntermediaryApplicationStatus.Pending))
            throw new ConflictException("intermediary-application.already-pending", "An application is already pending.");

        var application = IntermediaryApplication.Submit(
            applicant, request.Kind, request.OrganizationName, request.RegistrationNumber, request.Motivation, request.CharterAccepted, timeProvider.GetUtcNow());
        repository.Add(application);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return IntermediaryApplicationDto.From(application);
    }

    public async Task<IntermediaryApplicationDto> Handle(ApproveIntermediaryApplicationCommand request, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();
        var reviewer = currentUser.AsSensitiveSoul();
        var application = await repository.GetRequiredAsync(request.Id, cancellationToken);

        application.Approve(reviewer, request.Note, timeProvider.GetUtcNow());
        if (application.CharterAcceptedAt is { } acceptedAt)
        {
            var standing = await standingRepository.GetOrAddAsync(application.Applicant, cancellationToken);
            standing.AcceptCharter(acceptedAt);
        }

        // The role is granted first: the operation is idempotent, so if saving fails the admin can simply retry.
        await identityProviderAdmin.AssignRoleAsync(application.Applicant.Id, Roles.Intermediary, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return IntermediaryApplicationDto.From(application);
    }

    public async Task<IntermediaryApplicationDto> Handle(RejectIntermediaryApplicationCommand request, CancellationToken cancellationToken)
    {
        currentUser.EnsureAdmin();
        var reviewer = currentUser.AsSensitiveSoul();
        var application = await repository.GetRequiredAsync(request.Id, cancellationToken);

        application.Reject(reviewer, request.Note, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return IntermediaryApplicationDto.From(application);
    }
}
