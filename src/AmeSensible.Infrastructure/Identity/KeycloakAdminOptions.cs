namespace AmeSensible.Infrastructure.Identity;

/// <summary>
/// Service account used by the backend to administrate the realm (grant roles).
/// </summary>
public sealed class KeycloakAdminOptions
{
    public const string SectionName = "Keycloak:Admin";

    /// <summary>Keycloak base URL reachable from the API (e.g. http://keycloak:8080/auth).</summary>
    public string BaseUrl { get; set; } = "";

    public string Realm { get; set; } = "amesensible";

    public string ClientId { get; set; } = "amesensible-backend";

    public string ClientSecret { get; set; } = "";
}
