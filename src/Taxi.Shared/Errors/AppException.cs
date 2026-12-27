using Taxi.Shared.Primitives;

namespace Taxi.Shared.Errors;

/// <summary>
/// An expected failure with a code. The host turns it into a problem document, so nobody else
/// writes a status or a body. The message is the code alone: a log line holds no data of a person.
/// </summary>
public sealed class AppException : Exception
{
    public AppException(
        ErrorCode error,
        IReadOnlyDictionary<string, IReadOnlyList<FieldError>>? fields = null,
        Exception? cause = null)
        : base(error.Code, cause)
    {
        Error = error;
        Fields = fields;
    }

    public ErrorCode Error { get; }

    /// <summary>The refused fields, for a validation error. See <see cref="Validation"/>.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<FieldError>>? Fields { get; }

    /// <summary>For a wrong code of any kind: how many attempts are left. It is a member of the answer.</summary>
    public int? AttemptsLeft { get; init; }

    /// <summary>For <c>common.rate_limited</c>: when the same request can work. It is the header <c>Retry-After</c>.</summary>
    public TimeSpan? RetryAfter { get; init; }

    /// <summary>
    /// For <c>trips.not_at_pickup</c>: how many whole metres lie between the driver and the pickup point, when a
    /// place of the driver is known. It is a member of the answer.
    /// </summary>
    public int? DistanceMetres { get; init; }

    /// <summary>
    /// For a border that is refused: where. No path of the interface answers with it yet, so the problem
    /// document has no such member. It is a place, so it goes to the person who sent it and into no log.
    /// </summary>
    public GeoPoint? At { get; init; }

    /// <summary>For a refusal because of other records: how many of them stand in the way.</summary>
    public int? InTheWay { get; init; }

    /// <summary>
    /// For a refusal because of another record: a sentence that names it, for the person who is refused. The
    /// texts of the code cannot say it, because they are the same every time.
    /// </summary>
    public LocalizedText? Reason { get; init; }
}
