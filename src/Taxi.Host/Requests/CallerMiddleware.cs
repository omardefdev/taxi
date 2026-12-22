using Microsoft.Net.Http.Headers;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.Host.Requests;

/// <summary>
/// Finds out who sends a request, before anything of the endpoint runs. The rules are in
/// <see cref="CallerRules"/>, so a new endpoint is protected without a line of its own. The module
/// Identity checks the token and knows the errors. A path that does not exist is answered with 404
/// as before.
/// </summary>
internal sealed class CallerMiddleware(RequestDelegate next)
{
    /// <summary>How a token stands in the header <c>Authorization</c>.</summary>
    public const string Scheme = "Bearer";

    private static readonly PathString[] WithoutSession =
        [ApiRoutes.Prefix + ApiRoutes.Public, ApiRoutes.Prefix + ApiRoutes.Webhooks, ApiRoutes.Prefix + ApiRoutes.Auth];

    public async Task InvokeAsync(HttpContext context, RequestContext request)
    {
        if (context.GetEndpoint() is RouteEndpoint endpoint && RuleOf(context.Request.Path, endpoint.Metadata) is { } rule)
        {
            // Asked for here and not above, so that a path without a session needs nothing of the module.
            var callers = context.RequestServices.GetRequiredService<ICallerCheck>();
            request.Caller = await callers.CheckAsync(TokenOf(context.Request), rule, context.RequestAborted);
        }

        await next(context);
    }

    /// <summary>What an endpoint asks of its caller, or null when it needs no session.</summary>
    public static CallerRule? RuleOf(PathString path, IEnumerable<object> metadata)
    {
        var marks = metadata as IReadOnlyCollection<object> ?? [.. metadata];
        var mark = marks.OfType<RequiredSession>().LastOrDefault();
        if (mark is null
            && (!IsIn(path, ApiRoutes.Prefix) || Array.Exists(WithoutSession, open => IsIn(path, open))))
        {
            return null;
        }

        return new(mark?.Kind ?? KindOf(path), marks.OfType<OpenWhileRegistering>().Any());
    }

    private static AccountKind? KindOf(PathString path) =>
        IsIn(path, ApiRoutes.Prefix + ApiRoutes.Rider) ? AccountKind.Rider
        : IsIn(path, ApiRoutes.Prefix + ApiRoutes.Driver) ? AccountKind.Driver
        : null;

    private static bool IsIn(PathString path, PathString group) =>
        path.StartsWithSegments(group, StringComparison.OrdinalIgnoreCase);

    private static string? TokenOf(HttpRequest request) =>
        System.Net.Http.Headers.AuthenticationHeaderValue.TryParse(request.Headers[HeaderNames.Authorization], out var header)
        && string.Equals(header.Scheme, Scheme, StringComparison.OrdinalIgnoreCase)
            ? header.Parameter
            : null;
}
