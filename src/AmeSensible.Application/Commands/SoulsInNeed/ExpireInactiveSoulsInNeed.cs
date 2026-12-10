using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using MediatR;

namespace AmeSensible.Application.Commands.SoulsInNeed;

/// <summary>
/// System job: expires the reports without activity for <see cref="SoulInNeed.InactivityPeriod"/>
/// (their exact position is erased). Returns the number of expired reports.
/// </summary>
public sealed record ExpireInactiveSoulsInNeedCommand(int BatchSize = 200) : IRequest<int>;

public sealed class ExpireInactiveSoulsInNeedHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ExpireInactiveSoulsInNeedCommand, int>
{
    public async Task<int> Handle(ExpireInactiveSoulsInNeedCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var inactive = await soulInNeedRepository.GetActiveWithoutActivitySinceAsync(
            now - SoulInNeed.InactivityPeriod, request.BatchSize, cancellationToken);

        foreach (var soulInNeed in inactive)
            soulInNeed.Expire(now);

        if (inactive.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return inactive.Count;
    }
}
