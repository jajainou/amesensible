using AmeSensible.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AmeSensible.Specs.Support;

/// <summary>
/// SQLite cannot compare or sort <see cref="DateTimeOffset"/> values: they are stored as sortable binary values.
/// </summary>
public sealed class SqliteAmeSensibleDbContext(DbContextOptions<SqliteAmeSensibleDbContext> options) : AmeSensibleDbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        configurationBuilder.Properties<DateTimeOffset?>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }
}
