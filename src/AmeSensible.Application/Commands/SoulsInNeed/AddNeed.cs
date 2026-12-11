using AmeSensible.Application.Common;
using AmeSensible.Application.DTOs;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using MediatR;

namespace AmeSensible.Application.Commands.SoulsInNeed;

/// <summary>Any Sensitive Soul can add a need to an active Soul In Need.</summary>
public sealed record AddNeedCommand(long SoulInNeedId, HelpCategory Category, string? Description, bool IsUrgent = false) : IRequest<SoulInNeedDto>;

public sealed class AddNeedHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<AddNeedCommand, SoulInNeedDto>
{
    public async Task<SoulInNeedDto> Handle(AddNeedCommand request, CancellationToken cancellationToken)
    {
        var user = currentUser.AsSensitiveSoul();
        var soulInNeed = await soulInNeedRepository.GetRequiredAsync(request.SoulInNeedId, cancellationToken);

        soulInNeed.AddNeed(request.Category, request.Description, timeProvider.GetUtcNow(), request.IsUrgent);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return SoulInNeedDto.From(soulInNeed, user.Id);
    }
}
