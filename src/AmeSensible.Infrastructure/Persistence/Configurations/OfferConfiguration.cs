using AmeSensible.Domain.Aggregates;
using AmeSensible.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

internal sealed class OfferConfiguration : IEntityTypeConfiguration<Offer>
{
    public void Configure(EntityTypeBuilder<Offer> builder)
    {
        builder.ToTable("offers");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedOnAdd();
        builder.Ignore(o => o.DomainEvents);

        builder.Property(o => o.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Title).HasMaxLength(Offer.TitleMaxLength).IsRequired();
        builder.Property(o => o.Description).HasMaxLength(Offer.DescriptionMaxLength);
        builder.Property(o => o.LossReason).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.HandoverCode).HasMaxLength(Offer.HandoverCodeLength);
        builder.Property(o => o.LossNote).HasMaxLength(Offer.LossNoteMaxLength);
        builder.HasIndex(o => new { o.Status, o.Category });

        builder.HasSoul(o => o.Donor, "donor");
        builder.HasSoul(o => o.Holder, "holder");
        builder.HasOptionalSoul(o => o.ReservedBy, "reserved_by");
        builder.HasOptionalGps(o => o.PickupPosition, "pickup");
        builder.HasOptionalGps(o => o.PublicPosition, "public");

        builder.HasMany(o => o.Handovers)
            .WithOne()
            .HasForeignKey("OfferId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Handovers)
            .HasField("_handovers")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class OfferHandoverConfiguration : IEntityTypeConfiguration<OfferHandover>
{
    public void Configure(EntityTypeBuilder<OfferHandover> builder)
    {
        builder.ToTable("offer_handovers");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedOnAdd();
        builder.HasSoul(h => h.From, "from");
        builder.HasSoul(h => h.To, "to");
    }
}
