using System.Security.Claims;
using AmeSensible.Application.ServiceInterfaces;

namespace AmeSensible.Api.Services;

/// <summary>
/// Current user taken from the Keycloak access token (claims are not remapped: <c>sub</c>, <c>roles</c>…).
/// </summary>
internal sealed class HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public string? Id => Principal?.Identity?.IsAuthenticated == true ? Principal.FindFirstValue("sub") : null;

    public string DisplayName =>
        Principal?.FindFirstValue("name")
        ?? Principal?.FindFirstValue("preferred_username")
        ?? "?";

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;
}
