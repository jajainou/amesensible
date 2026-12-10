using AmeSensible.Application.Common;

namespace AmeSensible.Api.Authorization;

public static class Policies
{
    public const string Intermediary = nameof(Intermediary);
    public const string Admin = nameof(Admin);

    public static IServiceCollection AddAmeSensibleAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Intermediary, p => p.RequireRole(Roles.Intermediary, Roles.Admin))
            .AddPolicy(Admin, p => p.RequireRole(Roles.Admin));
        return services;
    }
}
