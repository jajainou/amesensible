using AmeSensible.Application;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Infrastructure;
using AmeSensible.Infrastructure.Persistence;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace AmeSensible.Specs.Support;

/// <summary>
/// Drives the application layer like the API does: one DI scope (and DbContext) per request,
/// real MediatR pipeline (validation), real repositories over an in-memory database (one per scenario).
/// </summary>
public sealed class AppDriver : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _services;
    private readonly Dictionary<string, TestActor> _actors = new(StringComparer.OrdinalIgnoreCase);

    public AppDriver()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        // In-memory SQLite database: relational, isolated per scenario, kept alive by the open connection.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        services.AddDbContext<AmeSensibleDbContext, SqliteAmeSensibleDbContext>(o => o.UseSqlite(_connection));
        services.AddPersistence();
        services.AddSingleton(CurrentUser);
        services.AddSingleton<ICurrentUser>(CurrentUser);
        services.AddSingleton(IdentityProvider);
        services.AddSingleton<IIdentityProviderAdmin>(IdentityProvider);
        services.AddSingleton<TimeProvider>(Clock);
        _services = services.BuildServiceProvider();

        using (var scope = _services.CreateScope())
            scope.ServiceProvider.GetRequiredService<AmeSensibleDbContext>().Database.EnsureCreated();

        Register(Moderator, TestRoles.Admin);
    }

    /// <summary>Hidden administrator used by assertions to read the state.</summary>
    public const string Moderator = "__moderator";

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

    public FakeCurrentUser CurrentUser { get; } = new();

    public FakeIdentityProviderAdmin IdentityProvider { get; } = new();

    /// <summary>The error raised by the last request sent with <see cref="TrySend{T}"/>.</summary>
    public Exception? LastError { get; private set; }

    public TestActor Register(string name, IReadOnlySet<string> roles)
    {
        var actor = new TestActor($"user-{name.ToLowerInvariant()}", name, roles);
        _actors[name] = actor;
        return actor;
    }

    public TestActor Actor(string name) =>
        _actors.TryGetValue(name, out var actor) ? actor : Register(name, TestRoles.SensitiveSoul);

    /// <summary>Sends a request as the given actor (null = anonymous). Throws on error.</summary>
    public async Task<T> Send<T>(string? actorName, IRequest<T> request)
    {
        CurrentUser.Actor = actorName is null ? null : Actor(actorName);
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    /// <summary>Sends a request and records the error instead of throwing.</summary>
    public async Task<T?> TrySend<T>(string? actorName, IRequest<T> request)
    {
        LastError = null;
        try
        {
            return await Send(actorName, request);
        }
        catch (Exception ex)
        {
            LastError = ex;
            return default;
        }
    }

    /// <summary>Same as <see cref="TrySend{T}"/>, for the requests without response.</summary>
    public async Task TrySend(string? actorName, IRequest request)
    {
        LastError = null;
        CurrentUser.Actor = actorName is null ? null : Actor(actorName);
        await using var scope = _services.CreateAsyncScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
        }
        catch (Exception ex)
        {
            LastError = ex;
        }
    }

    /// <summary>Direct read access to the persisted state, for assertions that the API does not expose.</summary>
    public async Task<T> Inspect<T>(Func<AmeSensibleDbContext, Task<T>> query)
    {
        await using var scope = _services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AmeSensibleDbContext>());
    }

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }
}
