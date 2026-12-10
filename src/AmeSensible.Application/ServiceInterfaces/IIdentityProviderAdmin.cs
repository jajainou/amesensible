namespace AmeSensible.Application.ServiceInterfaces;

/// <summary>
/// Administration of the identity provider (Keycloak): roles are managed there.
/// </summary>
public interface IIdentityProviderAdmin
{
    /// <summary>Grants a realm role to a user. Idempotent.</summary>
    Task AssignRoleAsync(string userId, string role, CancellationToken cancellationToken = default);
}
