using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AmeSensible.Infrastructure.Persistence.Repositories;

internal sealed class IntermediaryApplicationRepository(AmeSensibleDbContext context) : IIntermediaryApplicationRepository
{
    public Task<IntermediaryApplication?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        context.IntermediaryApplications.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<IReadOnlyList<IntermediaryApplication>> GetByApplicantAsync(string userId, CancellationToken cancellationToken = default) =>
        await context.IntermediaryApplications
            .Where(a => a.Applicant.Id == userId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<IntermediaryApplication>> GetByStatusAsync(IntermediaryApplicationStatus status, CancellationToken cancellationToken = default) =>
        await context.IntermediaryApplications
            .Where(a => a.Status == status)
            .Take(500)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<IntermediaryApplication>> GetByRegistrationNumbersAsync(IReadOnlyCollection<string> numbers, CancellationToken cancellationToken = default) =>
        numbers.Count == 0
            ? []
            : await context.IntermediaryApplications
                .Where(a => numbers.Contains(a.RegistrationNumber!))
                .ToListAsync(cancellationToken);

    public void Add(IntermediaryApplication application) => context.IntermediaryApplications.Add(application);
}
