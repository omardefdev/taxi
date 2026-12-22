using Taxi.Persistence;

namespace Taxi.Host;

/// <summary>The operational paths. They stand outside <c>/api/v1</c> and serve no app.</summary>
internal static class HealthEndpoints
{
    public static void MapHealth(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", () => TypedResults.Ok(HealthResponse.Ok));
        endpoints.MapGet("/health/ready", ReadyAsync);
    }

    private static async Task<IResult> ReadyAsync(DatabaseReadiness database, CancellationToken cancellationToken) =>
        await database.IsReachableAsync(cancellationToken)
            ? TypedResults.Ok(HealthResponse.Ok)
            : TypedResults.Json(HealthResponse.Unavailable, statusCode: StatusCodes.Status503ServiceUnavailable);
}
