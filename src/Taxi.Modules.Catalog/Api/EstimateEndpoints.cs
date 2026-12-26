using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Catalog.Application.Estimates;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Catalog.Api;

/// <summary>
/// The two ends of a trip that a rider thinks of. It is no record, because a record would write both places
/// into every log line that names it.
/// </summary>
internal sealed class EstimateFaresBody
{
    public required GeoPoint Pickup { get; init; }

    /// <summary>At least 50 metres from the pickup point, as the crow flies.</summary>
    public required GeoPoint Dropoff { get; init; }
}

/// <summary>What the rider asks before a trip (F-02, F-04).</summary>
internal static class EstimateEndpoints
{
    public static void MapEstimates(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapApi().MapGroup("/catalog").ForRiders().MapPost("/estimates", async (
                EstimateFaresBody body,
                IRequestContext request,
                EstimateService estimates,
                CancellationToken cancellationToken) =>
            {
                // A body can say null in place of a point.
                new Validation()
                    .Require(body.Pickup is not null, "pickup", FieldError.Required)
                    .Require(body.Dropoff is not null, "dropoff", FieldError.Required)
                    .ThrowIfAny();
                return TypedResults.Ok(await estimates.MakeAsync(
                    request.RequireCaller().AccountId, body.Pickup!, body.Dropoff!, request.Language, cancellationToken));
            })
            .WithName("EstimateFares")
            .WithSummary("Estimates the fare of a trip for each service type that is offered at the pickup point.");
}
