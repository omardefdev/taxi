using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

/// <summary>Where a push service finds the app. It is no record, because a record would write the value into every log line that names it.</summary>
internal sealed class PushTokenBody
{
    /// <summary>The push service that gave the value.</summary>
    public required PushServiceName Service { get; init; }

    /// <summary>With `Fcm` it is the Firebase Installation ID, and not the older registration token. 1 to 512 characters.</summary>
    public required string Token { get; init; }
}

/// <summary>The push token of the device of the session, for riders and drivers (F-12).</summary>
internal static class PushTokenEndpoints
{
    public static void MapPushTokens(this IEndpointRouteBuilder endpoints)
    {
        var device = endpoints.MapApi().MapGroup("/devices/current");
        device.MapPut("/push-token", async (
                PushTokenBody body, IRequestContext request, PushTokens tokens, CancellationToken cancellationToken) =>
            {
                await tokens.StoreAsync(request.RequireCaller(), body.Service, body.Token, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("StorePushToken")
            .WithSummary("The app brings its push token, after a sign-in and at each start. It belongs to this device alone, and goes with the session.");
        device.MapDelete("/push-token", async (IRequestContext request, PushTokens tokens, CancellationToken cancellationToken) =>
            {
                await tokens.RemoveAsync(request.RequireCaller(), cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("RemovePushToken")
            .WithSummary("This device gets no push any more. A second time changes nothing.");
    }
}
