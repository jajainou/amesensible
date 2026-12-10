using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Application.Common;

public static class CurrentUserExtensions
{
    /// <summary>The current user as a Sensitive Soul. Throws when anonymous.</summary>
    public static SensitiveSoul AsSensitiveSoul(this ICurrentUser user) =>
        user.Id is { Length: > 0 } id
            ? new SensitiveSoul(id, user.DisplayName)
            : throw new ForbiddenAccessException("auth.required", "You must be authenticated.");

    public static bool IsIntermediary(this ICurrentUser user) =>
        user.IsInRole(Roles.Intermediary) || user.IsInRole(Roles.Admin);

    public static bool IsAdmin(this ICurrentUser user) => user.IsInRole(Roles.Admin);

    public static void EnsureIntermediary(this ICurrentUser user)
    {
        if (!user.IsIntermediary())
            throw new ForbiddenAccessException("auth.intermediary-required", "Only an intermediary can do this.");
    }

    public static void EnsureAdmin(this ICurrentUser user)
    {
        if (!user.IsAdmin())
            throw new ForbiddenAccessException("auth.admin-required", "Only an administrator can do this.");
    }
}
