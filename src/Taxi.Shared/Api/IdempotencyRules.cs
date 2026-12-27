using Microsoft.AspNetCore.Builder;

namespace Taxi.Shared.Api;

/// <summary>
/// A request that an app may send twice, because it did not see the answer (conventions, section 7). The
/// header has a key that the app made for one press of a button, and it is the same in every repeat.
/// </summary>
public static class IdempotencyRules
{
    /// <summary>The header with the key, a UUID.</summary>
    public const string HeaderName = "Idempotency-Key";

    /// <summary>
    /// Asks for the header, and answers a repeat with the first answer. The endpoint makes its change through
    /// <see cref="Requests.IKeptAnswers"/>, and only on a path with a session.
    /// </summary>
    /// <param name="endpoints">What gets the mark.</param>
    /// <param name="module">The module that makes the change. Its context calls <c>MapKeptAnswers</c>.</param>
    public static TBuilder RequireIdempotencyKey<TBuilder>(this TBuilder endpoints, string module)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new RequiredIdempotencyKey(module));
}

/// <summary>The mark of an endpoint that needs a key.</summary>
/// <param name="Module">One of <see cref="ModuleNames"/>.</param>
public sealed record RequiredIdempotencyKey(string Module);
