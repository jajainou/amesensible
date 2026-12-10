namespace AmeSensible.Application.ServiceInterfaces;

/// <summary>
/// The authenticated user (authenticated by the IDP).
/// </summary>
public interface ICurrentUser
{
    /// <summary>IDP subject identifier, or <c>null</c> when anonymous.</summary>
    string? Id { get; }

    string DisplayName { get; }

    bool IsInRole(string role);
}
