using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.RepositoryInterfaces;
using AmeSensible.Infrastructure.Identity;
using AmeSensible.Infrastructure.Persistence;
using AmeSensible.Infrastructure.Persistence.Repositories;
using AmeSensible.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AmeSensible.Infrastructure;

public static class DI
{
    public const string ConnectionStringName = "AmeSensible";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is missing.");

        services.AddDbContext<AmeSensibleDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention());

        services.AddPersistence();
        services.AddIdentityProviderAdmin(configuration);
        services.AddHostedService<MaintenanceWorker>();

        return services;
    }

    /// <summary>
    /// Registers repositories and unit of work. The DbContext must be registered by the caller.
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AmeSensibleDbContext>());
        services.AddScoped<ISoulInNeedRepository, SoulInNeedRepository>();
        services.AddScoped<IOfferRepository, OfferRepository>();
        services.AddScoped<IDistributionPointRepository, DistributionPointRepository>();
        services.AddScoped<IIntermediaryApplicationRepository, IntermediaryApplicationRepository>();
        services.AddScoped<IIntermediaryStandingRepository, IntermediaryStandingRepository>();
        services.AddScoped<IAbuseReportRepository, AbuseReportRepository>();
        return services;
    }

    private static IServiceCollection AddIdentityProviderAdmin(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<KeycloakAdminOptions>()
            .Bind(configuration.GetSection(KeycloakAdminOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "Keycloak:Admin:BaseUrl must be an absolute URL.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ClientSecret), "Keycloak:Admin:ClientSecret is required.")
            .ValidateOnStart();

        services.AddHttpClient<IIdentityProviderAdmin, KeycloakAdminClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<KeycloakAdminOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        return services;
    }
}
