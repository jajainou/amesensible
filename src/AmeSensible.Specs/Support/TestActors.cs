using AmeSensible.Application.Common;
using AmeSensible.Application.ServiceInterfaces;

namespace AmeSensible.Specs.Support;

public sealed record TestActor(string Id, string Name, IReadOnlySet<string> Roles);

/// <summary>The user "authenticated" for the next request (null = anonymous).</summary>
public sealed class FakeCurrentUser : ICurrentUser
{
    public TestActor? Actor { get; set; }

    public string? Id => Actor?.Id;

    public string DisplayName => Actor?.Name ?? "?";

    public bool IsInRole(string role) => Actor?.Roles.Contains(role) ?? false;
}

/// <summary>Records the roles granted in the IDP.</summary>
public sealed class FakeIdentityProviderAdmin : IIdentityProviderAdmin
{
    public List<(string UserId, string Role)> AssignedRoles { get; } = [];

    public Task AssignRoleAsync(string userId, string role, CancellationToken cancellationToken = default)
    {
        AssignedRoles.Add((userId, role));
        return Task.CompletedTask;
    }
}

public static class TestRoles
{
    public static readonly IReadOnlySet<string> SensitiveSoul = new HashSet<string> { Roles.SensitiveSoul };
    public static readonly IReadOnlySet<string> Intermediary = new HashSet<string> { Roles.SensitiveSoul, Roles.Intermediary };
    public static readonly IReadOnlySet<string> Admin = new HashSet<string> { Roles.SensitiveSoul, Roles.Admin };
}
