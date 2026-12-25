using Taxi.Host.Deployment;
using Taxi.Persistence;

namespace Taxi.Host;

/// <summary>The operational paths. They stand outside <c>/api/v1</c> and serve no app. The proxy hides them from the world.</summary>
internal static class HealthEndpoints
{
    /// <summary>The process runs, and says which version it is.</summary>
    public const string Path = "/health";

    /// <summary>The server can also reach its database.</summary>
    public const string Ready = "/health/ready";

    public static void MapHealth(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Path, (ServerVersion version) => TypedResults.Ok(HealthResponse.Ok(version.Text)));
        endpoints.MapGet(Ready, ReadyAsync);
    }

    private static async Task<IResult> ReadyAsync(
        DatabaseReadiness database, ServerVersion version, CancellationToken cancellationToken) =>
        await database.IsReachableAsync(cancellationToken)
            ? TypedResults.Ok(HealthResponse.Ok(version.Text))
            : TypedResults.Json(HealthResponse.Unavailable(version.Text), statusCode: StatusCodes.Status503ServiceUnavailable);
}
