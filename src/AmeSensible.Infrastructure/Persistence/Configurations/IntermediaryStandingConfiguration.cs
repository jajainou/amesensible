using AmeSensible.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

internal sealed class IntermediaryStandingConfiguration : IEntityTypeConfiguration<IntermediaryStanding>
{
    public void Configure(EntityTypeBuilder<IntermediaryStanding> builder)
    {
        builder.ToTable("intermediary_standings");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.Ignore(s => s.DomainEvents);

        builder.Property(s => s.SuspensionReason).HasMaxLength(IntermediaryStanding.ReasonMaxLength);

        // One standing per INT: unique index created in SQL by the migration (column of a complex type).
        builder.HasSoul(s => s.Intermediary, "intermediary");
        builder.HasOptionalSoul(s => s.SuspendedBy, "suspended_by");
    }
}
