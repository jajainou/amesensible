using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

internal sealed class DistributionPointConfiguration : IEntityTypeConfiguration<DistributionPoint>
{
    public void Configure(EntityTypeBuilder<DistributionPoint> builder)
    {
        builder.ToTable("distribution_points");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Ignore(p => p.DomainEvents);

        builder.Property(p => p.Name).HasMaxLength(DistributionPoint.NameMaxLength).IsRequired();
        builder.Property(p => p.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(p => p.Address).HasMaxLength(DistributionPoint.AddressMaxLength).IsRequired();
        builder.Property(p => p.OpeningHours).HasMaxLength(DistributionPoint.TextMaxLength);
        builder.Property(p => p.Contact).HasMaxLength(DistributionPoint.ContactMaxLength);
        builder.Property(p => p.Description).HasMaxLength(DistributionPoint.TextMaxLength);
        builder.HasIndex(p => p.IsActive);

        builder.Ignore(p => p.Categories);
        builder.PrimitiveCollection<List<HelpCategory>>("_categories")
            .HasColumnName("categories")
            .ElementType(e => e.HasConversion<string>())
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();

        builder.HasGps(p => p.Position, "position");
        builder.HasSoul(p => p.Manager, "manager");
    }
}
