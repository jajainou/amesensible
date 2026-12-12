using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

internal sealed class IntermediaryApplicationConfiguration : IEntityTypeConfiguration<IntermediaryApplication>
{
    public void Configure(EntityTypeBuilder<IntermediaryApplication> builder)
    {
        builder.ToTable("intermediary_applications");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.Ignore(a => a.DomainEvents);

        builder.Property(a => a.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.OrganizationName).HasMaxLength(IntermediaryApplication.OrganizationNameMaxLength).IsRequired();
        builder.Property(a => a.Motivation).HasMaxLength(IntermediaryApplication.MotivationMaxLength).IsRequired();
        builder.Property(a => a.ReviewNote).HasMaxLength(IntermediaryApplication.NoteMaxLength);
        builder.Property(a => a.RegistrationNumber).HasMaxLength(RegistrationNumber.MaxLength);
        builder.HasIndex(a => a.Status);
        builder.HasIndex(a => a.RegistrationNumber);

        builder.HasSoul(a => a.Applicant, "applicant");
        builder.HasOptionalSoul(a => a.ReviewedBy, "reviewed_by");
    }
}
