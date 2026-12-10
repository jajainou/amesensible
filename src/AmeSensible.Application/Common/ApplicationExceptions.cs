namespace AmeSensible.Application.Common;

public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' was not found.")
{
    public string Resource { get; } = resource;
}

public sealed class ForbiddenAccessException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Conflicting state: concurrent modification or duplicate.</summary>
public sealed class ConflictException(string code, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string Code { get; } = code;
}
