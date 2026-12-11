using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Entities;
using AmeSensible.Domain.RepositoryInterfaces;
using MediatR;

namespace AmeSensible.Application.Commands.SoulsInNeed;

/// <summary>
/// System job: the needs taken charge of for more than <see cref="Need.TakeChargeDuration"/> without being fulfilled
/// are open again, so that someone else can help. Returns the number of released needs.
/// </summary>
public sealed record ReleaseOverdueTakenChargesCommand(int BatchSize = 200) : IRequest<int>;

public sealed class ReleaseOverdueTakenChargesHandler(
    ISoulInNeedRepository soulInNeedRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ReleaseOverdueTakenChargesCommand, int>
{
    public async Task<int> Handle(ReleaseOverdueTakenChargesCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var soulsInNeed = await soulInNeedRepository.GetActiveWithNeedTakenChargeSinceAsync(
            now - Need.TakeChargeDuration, request.BatchSize, cancellationToken);

        var released = soulsInNeed.Sum(s => s.ReleaseOverdueTakenCharges(now));
        if (released > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return released;
    }
}
