using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Taxi.Shared.Json;

namespace Taxi.Shared.Requests;

/// <summary>
/// Makes one change of a request that comes twice, and gives both the same answer. The answer is stored in the
/// transaction of the change, in the schema of the module that makes it.
/// </summary>
public interface IKeptAnswers
{
    /// <summary>
    /// The first answer to a request, or null when its key is new. The same key with another body fails with
    /// <c>common.idempotency_key_reused</c>. The host asks before the endpoint runs.
    /// </summary>
    Task<KeptAnswer?> FindAsync(RepeatableRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Runs a change and keeps its answer. A second request with the key waits for the first one, and gets its
    /// answer. When the change fails, nothing is kept, and the next request with the key is a new one.
    /// </summary>
    /// <param name="request">From <see cref="IRequestContext.RequireRepeatable"/>.</param>
    /// <param name="change">Saves through the context of the module, in the transaction that is open then.</param>
    /// <param name="cancellationToken">Ends the change.</param>
    Task<KeptAnswer> OnceAsync(RepeatableRequest request, Func<Task<KeptAnswer>> change, CancellationToken cancellationToken);
}

/// <summary>What tells one request from another: a key belongs to one account and one path.</summary>
public sealed class RepeatableRequest
{
    /// <summary>The module that makes the change.</summary>
    public required string Module { get; init; }

    public required Guid AccountId { get; init; }

    /// <summary>The path as it was asked for, in lower case.</summary>
    public required string Path { get; init; }

    public required Guid Key { get; init; }

    /// <summary>
    /// The SHA-256 of what the body says. Two bodies are the same when they are the same JSON: the order of the
    /// members and the spaces between them do not count.
    /// </summary>
    public required IReadOnlyList<byte> BodyHash { get; init; }
}

/// <summary>
/// An answer with its status, as it was given for the first time. It is no record, because the body may hold
/// places of a person.
/// </summary>
public sealed class KeptAnswer : IResult
{
    private const string MediaType = "application/json; charset=utf-8";

    private static readonly JsonSerializerOptions Options = CreateOptions();

    public KeptAnswer(int status, string body) => (Status, Body) = (status, body);

    public int Status { get; }

    /// <summary>The body as a text of JSON.</summary>
    public string Body { get; }

    /// <summary>An answer with a body, in the same form as every other answer of the server.</summary>
    public static KeptAnswer Of<T>(int status, T body) => new(status, JsonSerializer.Serialize(body, Options));

    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = Status;
        httpContext.Response.ContentType = MediaType;
        return httpContext.Response.WriteAsync(Body, Encoding.UTF8, httpContext.RequestAborted);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        // The framework writes the letters of a language as they are, and so does this.
        var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        JsonRules.Apply(options);
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
