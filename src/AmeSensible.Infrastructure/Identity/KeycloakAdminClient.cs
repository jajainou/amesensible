using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using AmeSensible.Application.ServiceInterfaces;
using Microsoft.Extensions.Options;

namespace AmeSensible.Infrastructure.Identity;

/// <summary>
/// Keycloak Admin REST API client (client credentials of the <c>amesensible-backend</c> service account).
/// </summary>
internal sealed class KeycloakAdminClient(HttpClient httpClient, IOptions<KeycloakAdminOptions> options, TimeProvider timeProvider)
    : IIdentityProviderAdmin
{
    private readonly KeycloakAdminOptions _options = options.Value;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _accessTokenExpiresAt;

    public async Task AssignRoleAsync(string userId, string role, CancellationToken cancellationToken = default)
    {
        var realm = Uri.EscapeDataString(_options.Realm);

        using var roleRequest = await CreateRequestAsync(HttpMethod.Get, $"admin/realms/{realm}/roles/{Uri.EscapeDataString(role)}", cancellationToken);
        using var roleResponse = await httpClient.SendAsync(roleRequest, cancellationToken);
        roleResponse.EnsureSuccessStatusCode();
        var roleRepresentation = await roleResponse.Content.ReadFromJsonAsync<RoleRepresentation>(cancellationToken)
                                 ?? throw new InvalidOperationException($"Role '{role}' not found in realm '{_options.Realm}'.");

        // Adding an already granted role is a no-op for Keycloak: the operation is idempotent.
        using var assignRequest = await CreateRequestAsync(HttpMethod.Post, $"admin/realms/{realm}/users/{Uri.EscapeDataString(userId)}/role-mappings/realm", cancellationToken);
        assignRequest.Content = JsonContent.Create(new[] { roleRepresentation });
        using var assignResponse = await httpClient.SendAsync(assignRequest, cancellationToken);
        assignResponse.EnsureSuccessStatusCode();
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string path, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetAccessTokenAsync(cancellationToken));
        return request;
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (_accessToken is not null && timeProvider.GetUtcNow() < _accessTokenExpiresAt)
                return _accessToken;

            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = _options.ClientId,
                ["client_secret"] = _options.ClientSecret,
            });
            using var response = await httpClient.PostAsync(
                $"realms/{Uri.EscapeDataString(_options.Realm)}/protocol/openid-connect/token", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
                        ?? throw new InvalidOperationException("Empty token response from Keycloak.");

            _accessToken = token.AccessToken;
            // Renew 30 s before the actual expiry.
            _accessTokenExpiresAt = timeProvider.GetUtcNow().AddSeconds(Math.Max(0, token.ExpiresIn - 30));
            return _accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);

    private sealed record RoleRepresentation(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("name")] string Name);
}
