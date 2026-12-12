using AmeSensible.Application.Common;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AmeSensible.Infrastructure.Persistence;

/// <summary>
/// EF Core context. It is also the unit of work: one <see cref="SaveChangesAsync"/> = one transaction,
/// which keeps multi-aggregate updates (e.g. distributing an offer to a Soul In Need) consistent.
/// </summary>
public class AmeSensibleDbContext : DbContext, IUnitOfWork
{
    public AmeSensibleDbContext(DbContextOptions<AmeSensibleDbContext> options) : base(options)
    {
    }

    /// <summary>For derived contexts (e.g. provider-specific test contexts).</summary>
    protected AmeSensibleDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<SoulInNeed> SoulsInNeed => Set<SoulInNeed>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<DistributionPoint> DistributionPoints => Set<DistributionPoint>();
    public DbSet<IntermediaryApplication> IntermediaryApplications => Set<IntermediaryApplication>();
    public DbSet<IntermediaryStanding> IntermediaryStandings => Set<IntermediaryStanding>();
    public DbSet<AbuseReport> AbuseReports => Set<AbuseReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AmeSensibleDbContext).Assembly);

        if (Database.IsNpgsql())
        {
            // Optimistic concurrency on every aggregate root, based on the PostgreSQL xmin system column.
            foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(e => typeof(AggregateRoot).IsAssignableFrom(e.ClrType)))
                modelBuilder.Entity(entityType.ClrType).Property<uint>("Version").IsRowVersion();
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictException("concurrency", "The data has been modified by someone else. Please reload and try again.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("concurrency", "The data has been created by someone else. Please reload and try again.", ex);
        }
    }
}
