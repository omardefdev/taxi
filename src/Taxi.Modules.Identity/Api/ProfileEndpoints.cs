using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

// The bodies are no records: a record would write a name into every log line that names it.

internal sealed class RegisterRiderBody
{
    /// <summary>2 to 60 letters.</summary>
    [Required]
    public string Name { get; init; } = "";
}

/// <summary>What is left out stays as it is.</summary>
internal sealed class ChangeRiderProfileBody
{
    public string? Name { get; init; }

    public Language? Language { get; init; }
}

/// <summary>What is left out stays as it is. Only staff change the rest of a driver.</summary>
internal sealed class ChangeDriverProfileBody
{
    public Language? Language { get; init; }
}

/// <summary>The registration of a rider, and the profiles (F-01 section 7).</summary>
internal static class ProfileEndpoints
{
    public static void MapProfiles(this IEndpointRouteBuilder endpoints)
    {
        var rider = endpoints.MapApi().MapGroup(ApiRoutes.Rider).OpenWhileRegistering();

        rider.MapPost("/registration", async (
                RegisterRiderBody body, IRequestContext request, Riders riders, CancellationToken cancellationToken) =>
                TypedResults.Ok(await riders.RegisterAsync(request.RequireCaller(), body.Name, cancellationToken)))
            .WithName("RegisterRider")
            .WithSummary("Gives a new rider a name. The account becomes Active when both documents are accepted too. For an active rider it changes nothing.");

        rider.MapGet("/profile", async (IRequestContext request, Riders riders, CancellationToken cancellationToken) =>
                TypedResults.Ok(await riders.GetAsync(request.RequireCaller(), cancellationToken)))
            .WithName("GetRiderProfile")
            .WithSummary("The name, the language and the state of the own account.");

        rider.MapPatch("/profile", async (
                ChangeRiderProfileBody body, IRequestContext request, Riders riders, CancellationToken cancellationToken) =>
                TypedResults.Ok(await riders.ChangeAsync(
                    request.RequireCaller(), body.Name, body.Language, cancellationToken)))
            .WithName("ChangeRiderProfile")
            .WithSummary("Changes the name or the language. The name needs a finished registration.");

        var driver = endpoints.MapApi().MapGroup(ApiRoutes.Driver);

        driver.MapGet("/profile", async (IRequestContext request, Drivers drivers, CancellationToken cancellationToken) =>
                TypedResults.Ok(await drivers.GetAsync(request.RequireCaller(), cancellationToken)))
            .WithName("GetDriverProfile")
            .WithSummary("The name and the language of the own account.");

        driver.MapPatch("/profile", async (
                ChangeDriverProfileBody body, IRequestContext request, Drivers drivers, CancellationToken cancellationToken) =>
                TypedResults.Ok(await drivers.ChangeAsync(request.RequireCaller(), body.Language, cancellationToken)))
            .WithName("ChangeDriverProfile")
            .WithSummary("Changes the language.");
    }
}
