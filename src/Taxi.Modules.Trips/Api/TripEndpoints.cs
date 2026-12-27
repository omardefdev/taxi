using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Api;

/// <summary>What starts a trip. Everything else of it stands in the estimate.</summary>
internal sealed record RequestTripBody
{
    /// <summary>One item of the answer that estimated the fares. It starts one trip.</summary>
    public required Guid EstimateId { get; init; }

    /// <summary>How the rider will pay.</summary>
    public required PaymentMethod PaymentMethod { get; init; }
}

/// <summary>What starts a ride. It is no record, because a record would write the code into every log line that names it.</summary>
internal sealed class StartTripBody
{
    /// <summary>The code that the rider told the driver.</summary>
    [Required]
    public string Code { get; init; } = "";
}

/// <summary>The cash that the driver received. It is no record, because it may hold a text about a person.</summary>
internal sealed class ConfirmCashBody
{
    /// <summary>Not below zero and not above the final fare, in its currency.</summary>
    public required Money Received { get; init; }

    /// <summary>1 to 200 characters when the amount is below the final fare. Otherwise it is not kept.</summary>
    public string? LowerAmountReason { get; init; }
}

/// <summary>Why a trip is cancelled. It is no record, because it may hold a text about a person.</summary>
internal sealed class CancelTripBody
{
    /// <summary>One of the reasons of the caller: a rider has five, and a driver has four.</summary>
    public required CancellationReason Reason { get; init; }

    /// <summary>1 to 200 characters with "another reason". With another code it is not kept.</summary>
    public string? Text { get; init; }
}

/// <summary>The paths of a trip, for its rider and for its driver (F-05, F-08, F-09).</summary>
internal static class TripEndpoints
{
    public static void MapTrips(this IEndpointRouteBuilder endpoints)
    {
        var trips = endpoints.MapApi().MapGroup("/trips");
        trips.MapPost("", async (
                RequestTripBody body, IRequestContext request, TripRequests requests, IKeptAnswers answers, CancellationToken cancellationToken) =>
            {
                // The other modules are asked before the transaction that begins in the next line.
                var wish = await requests.PrepareAsync(request.RequireCaller().AccountId, body.EstimateId, cancellationToken);
                return await answers.OnceAsync(
                    request.RequireRepeatable(),
                    async () => KeptAnswer.Of(StatusCodes.Status201Created, request.Show(await requests.CreateAsync(wish, cancellationToken))),
                    cancellationToken);
            })
            .ForRiders()
            .RequireIdempotencyKey(ModuleNames.Trips)
            .Produces<TripAnswer>(StatusCodes.Status201Created)
            .WithName("RequestTrip")
            .WithSummary("Requests a trip with an estimate. The trip looks for a driver at once.");
        trips.MapGet("/current", async (IRequestContext request, TripReading reading, CancellationToken cancellationToken) =>
                TypedResults.Ok(new CurrentTripsAnswer
                {
                    Items = [.. (await reading.ListCurrentAsync(request.Party(), cancellationToken)).Select(request.Show)],
                }))
            .WithName("ListCurrentTrips")
            .WithSummary("The open trips of the rider, or the trip that the driver holds. None is an answer too.");
        trips.MapGet("/{id:guid}", async (Guid id, IRequestContext request, TripReading reading, CancellationToken cancellationToken) =>
                TypedResults.Ok(request.Show(await reading.GetAsync(id, request.Party(), cancellationToken))))
            .WithName("GetTrip")
            .WithSummary("One trip of the rider or of the driver.");
        trips.MapPost("/{id:guid}/arrive", async (Guid id, IRequestContext request, TripRide ride, CancellationToken cancellationToken) =>
                TypedResults.Ok(request.Show(await ride.ArriveAsync(request.Party(), id, cancellationToken))))
            .ForDrivers()
            .WithName("ArriveAtPickup")
            .WithSummary("The driver is at the pickup point. The place that his app sent last decides.");
        trips.MapPost("/{id:guid}/start", async (
                Guid id, StartTripBody body, IRequestContext request, TripRide ride, CancellationToken cancellationToken) =>
            {
                new Validation().Require(!string.IsNullOrWhiteSpace(body.Code), "code", FieldError.Required).ThrowIfAny();
                return TypedResults.Ok(request.Show(await ride.StartAsync(request.Party(), id, body.Code, cancellationToken)));
            })
            .ForDrivers()
            .WithName("StartTrip")
            .WithSummary("Starts the ride with the code of the rider.");
        trips.MapPost("/{id:guid}/end", async (Guid id, IRequestContext request, TripRide ride, CancellationToken cancellationToken) =>
                TypedResults.Ok(request.Show(await ride.EndAsync(request.Party(), id, cancellationToken))))
            .ForDrivers()
            .WithName("EndTrip")
            .WithSummary("Ends the ride. The answer has the final fare.");
        trips.MapPost("/{id:guid}/cash-payment", async (
                Guid id, ConfirmCashBody body, IRequestContext request, TripRide ride, IKeptAnswers answers, CancellationToken cancellationToken) =>
                await answers.OnceAsync(
                    request.RequireRepeatable(),
                    async () => KeptAnswer.Of(
                        StatusCodes.Status200OK,
                        request.Show(await ride.ConfirmCashAsync(
                            request.Party(), id, new(body.Received, body.LowerAmountReason), cancellationToken))),
                    cancellationToken))
            .ForDrivers()
            .RequireIdempotencyKey(ModuleNames.Trips)
            .Produces<TripAnswer>()
            .WithName("ConfirmCashPayment")
            .WithSummary("Confirms the cash that the driver received, and completes the trip.");
        trips.MapPost("/{id:guid}/cancel", async (
                Guid id, CancelTripBody body, IRequestContext request, TripCancellation cancellation, CancellationToken cancellationToken) =>
            {
                await cancellation.CancelAsync(request.Party(), id, body.Reason, body.Text, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("CancelTrip")
            .WithSummary("A rider cancels a trip that has not started. A driver gives it back, and it looks for another driver.");
        trips.MapPost("/{id:guid}/no-show", async (
                Guid id, IRequestContext request, TripCancellation cancellation, CancellationToken cancellationToken) =>
                TypedResults.Ok(request.Show(await cancellation.ReportNoShowAsync(request.Party(), id, cancellationToken))))
            .ForDrivers()
            .WithName("ReportNoShow")
            .WithSummary("The rider does not come to the pickup point. The state stays, and staff call the rider.");
    }

    /// <summary>Who calls, as a party of a trip.</summary>
    private static TripActor Party(this IRequestContext request)
    {
        var caller = request.RequireCaller();
        return caller.Kind == AccountKind.Rider ? TripActor.Rider(caller.AccountId) : TripActor.Driver(caller.AccountId);
    }

    private static TripAnswer Show(this IRequestContext request, Trip trip) =>
        TripAnswer.Of(trip, request.RequireCaller().Kind, request.Language);

    private static TripAnswer Show(this IRequestContext request, SeenTrip seen) =>
        TripAnswer.Of(seen.Trip, request.RequireCaller().Kind, request.Language, seen.Driver);
}
