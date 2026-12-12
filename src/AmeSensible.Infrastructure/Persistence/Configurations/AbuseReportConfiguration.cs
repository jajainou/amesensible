using AmeSensible.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

internal sealed class AbuseReportConfiguration : IEntityTypeConfiguration<AbuseReport>
{
    public void Configure(EntityTypeBuilder<AbuseReport> builder)
    {
        builder.ToTable("abuse_reports");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();
        builder.Ignore(r => r.DomainEvents);

        builder.Property(r => r.Reason).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Description).HasMaxLength(AbuseReport.DescriptionMaxLength).IsRequired();
        builder.Property(r => r.ReviewNote).HasMaxLength(AbuseReport.NoteMaxLength);
        builder.HasIndex(r => r.Status);

        builder.HasSoul(r => r.Reporter, "reporter");
        builder.HasSoul(r => r.Subject, "subject");
        builder.HasOptionalSoul(r => r.ReviewedBy, "reviewed_by");
    }
}
