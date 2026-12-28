using Taxi.Host.Deployment;
using Taxi.Persistence;
using Taxi.Persistence.Store;

namespace Taxi.Host;

/// <summary>The operational paths. They stand outside <c>/api/v1</c> and serve no app. The proxy hides them from the world.</summary>
internal static class HealthEndpoints
{
    /// <summary>The process runs, and says which version it is.</summary>
    public const string Path = "/health";

    /// <summary>The server can also reach its database, and its fast store when it names one.</summary>
    public const string Ready = "/health/ready";

    public static void MapHealth(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Path, (ServerVersion version) => TypedResults.Ok(HealthResponse.Ok(version.Text)));
        endpoints.MapGet(Ready, ReadyAsync);
    }

    private static async Task<IResult> ReadyAsync(
        DatabaseReadiness database, FastStore store, ServerVersion version, CancellationToken cancellationToken)
    {
        // Both at one time, because whoever asks does not wait for the sum.
        var answers = await Task.WhenAll(database.IsReachableAsync(cancellationToken), store.IsReachableAsync(cancellationToken));
        return answers.All(isReachable => isReachable)
            ? TypedResults.Ok(HealthResponse.Ok(version.Text))
            : TypedResults.Json(HealthResponse.Unavailable(version.Text), statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
