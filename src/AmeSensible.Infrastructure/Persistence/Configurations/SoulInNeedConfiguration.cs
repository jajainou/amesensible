using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

internal sealed class SoulInNeedConfiguration : IEntityTypeConfiguration<SoulInNeed>
{
    public void Configure(EntityTypeBuilder<SoulInNeed> builder)
    {
        builder.ToTable("souls_in_need");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();
        builder.Ignore(s => s.DomainEvents);

        builder.Property(s => s.Description).HasMaxLength(SoulInNeed.DescriptionMaxLength);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(s => new { s.Status, s.LastActivityAt });

        builder.HasGps(s => s.ExactPosition, "exact");
        builder.HasGps(s => s.PublicPosition, "public");
        builder.HasSoul(s => s.ReportedBy, "reported_by");

        builder.HasMany(s => s.Needs)
            .WithOne()
            .HasForeignKey("SoulInNeedId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Needs)
            .HasField("_needs")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        builder.HasMany(s => s.AbsenceReports)
            .WithOne()
            .HasForeignKey("SoulInNeedId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.AbsenceReports)
            .HasField("_absenceReports")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Ignore(s => s.HasUrgentNeed);
    }
}

internal sealed class AbsenceReportConfiguration : IEntityTypeConfiguration<AbsenceReport>
{
    public void Configure(EntityTypeBuilder<AbsenceReport> builder)
    {
        builder.ToTable("absence_reports");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.HasSoul(a => a.ReportedBy, "reported_by");
    }
}

internal sealed class NeedConfiguration : IEntityTypeConfiguration<Need>
{
    public void Configure(EntityTypeBuilder<Need> builder)
    {
        builder.ToTable("needs");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedOnAdd();
        builder.Property(n => n.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(n => n.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(n => n.Description).HasMaxLength(Need.DescriptionMaxLength);
        builder.Ignore(n => n.IsPending);
        builder.Ignore(n => n.TakenChargeUntil);
        builder.HasIndex(n => n.Status);

        builder.HasOptionalSoul(n => n.TakenChargeBy, "taken_charge_by");
        builder.HasOptionalSoul(n => n.FulfilledBy, "fulfilled_by");
    }
}
