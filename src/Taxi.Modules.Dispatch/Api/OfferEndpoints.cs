using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared;
using Taxi.Shared.Api;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Api;

/// <summary>The offer that waits for an answer of the driver, or none.</summary>
internal sealed class CurrentOfferAnswer
{
    /// <summary>Null when no offer is open, and when its trip does not search any more.</summary>
    public required OfferAnswer? Offer { get; init; }
}

/// <summary>What a driver needs to decide about a trip. It names nobody. It is no record, because it holds two places.</summary>
internal sealed class OfferAnswer
{
    public required Guid Id { get; init; }

    /// <summary>After this moment the offer takes no answer. The clock of the server counts.</summary>
    public required DateTimeOffset Deadline { get; init; }

    /// <summary>The whole seconds that are left. An app counts from here, because the clock of a phone can be wrong.</summary>
    public required int SecondsLeft { get; init; }

    public required OfferArrivalAnswer Arrival { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    public required OfferRouteAnswer PlannedRoute { get; init; }

    /// <summary>What the rider confirmed. The final fare follows the actual trip.</summary>
    public required Money EstimatedFare { get; init; }

    /// <summary>The name of the service type in the language of the driver.</summary>
    public required string ServiceType { get; init; }

    public required PaymentMethod PaymentMethod { get; init; }

    public static OfferAnswer Of(OfferCard card, Language language) => new()
    {
        Id = card.Offer.Id,
        Deadline = card.Offer.Deadline,
        SecondsLeft = card.SecondsLeft,
        Arrival = new(card.Offer.ArrivalSeconds, card.Offer.PickupMetres, card.Offer.Ordering),
        Pickup = card.Trip.Pickup,
        Dropoff = card.Trip.Dropoff,
        PlannedRoute = new(card.Trip.PlannedMetres, card.Trip.PlannedSeconds),
        EstimatedFare = card.Trip.EstimatedFare,
        ServiceType = card.Trip.ServiceType.In(language),
        PaymentMethod = card.Trip.PaymentMethod,
    };
}

/// <summary>The way of the driver to the pickup point, as it was when the offer was sent.</summary>
/// <param name="DurationSeconds">The arrival time without traffic, or null when the straight line was measured.</param>
/// <param name="DistanceMetres">On the roads, or as the crow flies.</param>
/// <param name="FoundBy">How both were found.</param>
internal sealed record OfferArrivalAnswer(int? DurationSeconds, int DistanceMetres, OfferOrdering FoundBy);

/// <summary>The ride itself, by the route of the estimate.</summary>
internal sealed record OfferRouteAnswer(int DistanceMetres, int DurationSeconds);

/// <summary>What the driver won. He is a party of the trip now, and reads it with its own path.</summary>
internal sealed record AcceptedOfferAnswer(Guid TripId);

/// <summary>What a driver does with an offer (F-05.4, F-06.3). No other account knows the paths.</summary>
internal static class OfferEndpoints
{
    public static void MapOffers(this IEndpointRouteBuilder endpoints)
    {
        var offers = endpoints.MapApi().MapGroup("/driver/offers");
        offers.MapGet("/current", async (
                IRequestContext request, OfferAnswers answers, OfferReceipts receipts, CancellationToken cancellationToken) =>
            {
                var card = await answers.FindCurrentAsync(request.RequireCaller().AccountId, cancellationToken);
                if (card is not null)
                {
                    await receipts.NoteAsync(card, cancellationToken);
                }

                return TypedResults.Ok(new CurrentOfferAnswer { Offer = card is null ? null : OfferAnswer.Of(card, request.Language) });
            })
            .WithName("GetCurrentOffer")
            .WithSummary("The open offer of the driver with what he needs to decide. None is an answer too.");
        offers.MapPost("/{id:guid}/accept", async (
                Guid id, IRequestContext request, OfferAnswers answers, CancellationToken cancellationToken) =>
                await answers.AcceptAsync(
                    request.RequireCaller().AccountId,
                    id,
                    request.RequireRepeatable(),
                    trip => KeptAnswer.Of(StatusCodes.Status200OK, new AcceptedOfferAnswer(trip)),
                    cancellationToken))
            .RequireIdempotencyKey(ModuleNames.Dispatch)
            .Produces<AcceptedOfferAnswer>()
            .WithName("AcceptOffer")
            .WithSummary("The driver takes the trip. The first acceptance of a trip wins.");
        offers.MapPost("/{id:guid}/reject", async (
                Guid id, IRequestContext request, OfferAnswers answers, CancellationToken cancellationToken) =>
            {
                await answers.RejectAsync(request.RequireCaller().AccountId, id, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("RejectOffer")
            .WithSummary("The driver says no, without a reason. He never gets this trip from a search again.");
    }
}
