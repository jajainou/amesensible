namespace AmeSensible.Domain.Exceptions;

/// <summary>
/// A business rule of the domain has been violated.
/// </summary>
public class DomainException(string code, string message) : Exception(message)
{
    /// <summary>Stable, machine-readable error code (used by the UI for translations).</summary>
    public string Code { get; } = code;
}

/// <summary>
/// The actor is not allowed to perform this operation on the aggregate.
/// </summary>
public sealed class DomainForbiddenException(string code, string message) : DomainException(code, message);
