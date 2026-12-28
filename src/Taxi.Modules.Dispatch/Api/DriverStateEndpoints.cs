using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Dispatch.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Dispatch.Api;

/// <summary>Whether a driver works. <c>DriverStateChanged</c> of the realtime channel says the same.</summary>
internal sealed record DriverStateAnswer
{
    /// <summary>Whether the driver wants offers.</summary>
    public required DriverWish Wish { get; init; }

    /// <summary>Whether the driver goes offline when the trip leaves him. Going online takes it back.</summary>
    public required bool OfflineAfterTrip { get; init; }

    /// <summary>Whether the server got a place of the driver a moment ago. Without that he gets no offer.</summary>
    public required bool IsPresent { get; init; }

    public required bool HoldsTrip { get; init; }

    /// <summary>It grows with every change. A message of the realtime channel has the same one, so an app keeps the newest.</summary>
    public required long Sequence { get; init; }

    public static DriverStateAnswer Of(DriverStateNow now) => new()
    {
        Wish = now.News.Wish,
        OfflineAfterTrip = now.News.OfflineAfterTrip,
        IsPresent = now.News.IsPresent,
        HoldsTrip = now.News.HoldsTrip,
        Sequence = now.Sequence,
    };
}

/// <summary>Online and offline (F-06). Every driver with a session may call the paths, and no other account knows them.</summary>
internal static class DriverStateEndpoints
{
    public static void MapDriverState(this IEndpointRouteBuilder endpoints)
    {
        var driver = endpoints.MapApi().MapGroup("/driver");
        driver.MapPost("/online", async (IRequestContext request, DriverWork work, CancellationToken cancellationToken) =>
                TypedResults.Ok(DriverStateAnswer.Of(await work.GoOnlineAsync(request.RequireCaller(), cancellationToken))))
            .WithName("GoOnline")
            .WithSummary("The driver wants offers from now on. It takes back an offline that waits for the end of a trip.");
        driver.MapPost("/offline", async (IRequestContext request, DriverWork work, CancellationToken cancellationToken) =>
                TypedResults.Ok(DriverStateAnswer.Of(await work.GoOfflineAsync(request.RequireCaller(), cancellationToken))))
            .WithName("GoOffline")
            .WithSummary("The driver wants no offers. Who holds a trip goes offline when the trip leaves him.");
        driver.MapGet("/state", async (IRequestContext request, DriverWork work, CancellationToken cancellationToken) =>
                TypedResults.Ok(DriverStateAnswer.Of(await work.ReadAsync(request.RequireCaller().AccountId, cancellationToken))))
            .WithName("GetDriverState")
            .WithSummary("Whether the driver is online, is present, and holds a trip.");
    }
}
