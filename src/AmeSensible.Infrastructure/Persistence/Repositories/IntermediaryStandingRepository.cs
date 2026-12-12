using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class IntermediaryStandingRepository(AmeSensibleDbContext context) : IIntermediaryStandingRepository
{
    public Task<IntermediaryStanding?> GetByUserAsync(string userId, CancellationToken cancellationToken = default) =>
        context.IntermediaryStandings.FirstOrDefaultAsync(s => s.Intermediary.Id == userId, cancellationToken);

    public async Task<IReadOnlyList<IntermediaryStanding>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.IntermediaryStandings.Take(1000).ToListAsync(cancellationToken);

    public void Add(IntermediaryStanding standing) => context.IntermediaryStandings.Add(standing);
}
