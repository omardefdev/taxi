namespace Taxi.Shared.Errors;

/// <summary>
/// An expected failure with a code. The host turns it into a problem document, so nobody else
/// writes a status or a body. The message is the code alone: a log line holds no data of a person.
/// </summary>
public sealed class AppException : Exception
{
    public AppException(ErrorCode error, IReadOnlyDictionary<string, object?>? extensions = null, Exception? cause = null)
        : base(error.Code, cause)
    {
        Error = error;
        Extensions = extensions ?? new Dictionary<string, object?>(StringComparer.Ordinal);
    }

    public ErrorCode Error { get; }

    /// <summary>More members of the problem document, by their name in JSON.</summary>
    public IReadOnlyDictionary<string, object?> Extensions { get; }
}
