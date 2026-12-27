using System.Text.Json.Serialization;

namespace Taxi.Host.Errors;

/// <summary>The body of every answer under <c>/api/v1</c> that is not a success (RFC 9457).</summary>
public sealed record ProblemDocument
{
    /// <summary>The media type of the body.</summary>
    public const string MediaType = "application/problem+json";

    /// <summary>The code as a URI. It names the kind of the problem and leads nowhere.</summary>
    public required string Type { get; init; }

    /// <summary>What kind of error it is, in the language of the request.</summary>
    public required string Title { get; init; }

    /// <summary>The HTTP status.</summary>
    public required int Status { get; init; }

    /// <summary>What the person can do, in the language of the request.</summary>
    public required string Detail { get; init; }

    /// <summary>The stable code. An app decides by it, and never by a text.</summary>
    public required string Code { get; init; }

    /// <summary>The identifier that also stands in the log lines of the request.</summary>
    public required string TraceId { get; init; }

    /// <summary>Only with <c>common.validation_failed</c>: the name of a field to its errors.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, IReadOnlyList<ProblemField>>? Errors { get; init; }

    /// <summary>Only with a wrong code: how many attempts are left.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AttemptsLeft { get; init; }

    /// <summary>Only with <c>trips.not_at_pickup</c>, when a place of the driver is known: the metres to the pickup point.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? DistanceMetres { get; init; }

    /// <summary>Only with <c>common.app_update_required</c>: the oldest version that still works.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MinimumVersion { get; init; }

    /// <summary>Only with <c>common.app_update_required</c>: where the new version is, when the address is set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DownloadUrl { get; init; }
}

/// <summary>Why one field is refused.</summary>
/// <param name="Code">The reason, for example <c>required</c>.</param>
/// <param name="Message">The same for a person, in the language of the request.</param>
public sealed record ProblemField(string Code, string Message);
