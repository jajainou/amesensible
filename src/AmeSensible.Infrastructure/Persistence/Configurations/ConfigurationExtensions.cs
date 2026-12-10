using System.Linq.Expressions;
using AmeSensible.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmeSensible.Infrastructure.Persistence.Configurations;

/// <summary>
/// Value objects are mapped as EF complex types (value semantics: the same instance can be shared,
/// e.g. the donor of an offer is also its first holder).
/// </summary>
internal static class ConfigurationExtensions
{
    // Optionality is inferred by EF from the nullable annotation of the mapped property.
    public static void HasGps<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, GpsCoordinate?>> property, string prefix)
        where T : class =>
        builder.ComplexProperty(property, gps =>
        {
            gps.Property(g => g.Latitude).HasColumnName($"{prefix}_latitude");
            gps.Property(g => g.Longitude).HasColumnName($"{prefix}_longitude");
        });

    public static void HasOptionalGps<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, GpsCoordinate?>> property, string prefix)
        where T : class => builder.HasGps(property, prefix);

    public static void HasSoul<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, SensitiveSoul?>> property, string prefix)
        where T : class =>
        builder.ComplexProperty(property, soul =>
        {
            soul.Property(s => s.Id).HasColumnName($"{prefix}_id").HasMaxLength(64);
            soul.Property(s => s.DisplayName).HasColumnName($"{prefix}_name").HasMaxLength(SensitiveSoul.DisplayNameMaxLength);
        });

    public static void HasOptionalSoul<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, SensitiveSoul?>> property, string prefix)
        where T : class => builder.HasSoul(property, prefix);
}
