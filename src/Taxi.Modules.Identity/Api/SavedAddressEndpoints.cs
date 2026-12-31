using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

// Neither the bodies nor the answers are records: a record would write a place into every log line that names it.

internal sealed class SaveAddressBody
{
    /// <summary>A UUID that the app makes when the person presses the button. It sends the same one with every repeat.</summary>
    public required Guid Id { get; init; }

    public required AddressType Type { get; init; }

    public required GeoPoint Place { get; init; }

    /// <summary>The rider's own word for the address: one line of at most 100 characters. It may be left out.</summary>
    public string? Description { get; init; }
}

/// <summary>What is left out stays as it is.</summary>
internal sealed class ChangeSavedAddressBody
{
    public AddressType? Type { get; init; }

    public GeoPoint? Place { get; init; }

    /// <summary>One line of at most 100 characters. An empty text takes the description away.</summary>
    public string? Description { get; init; }
}

internal sealed class SavedAddressAnswer
{
    public required Guid Id { get; init; }

    public required AddressType Type { get; init; }

    public required GeoPoint Place { get; init; }

    /// <summary>Empty when the rider gave none.</summary>
    public required string Description { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset ChangedAt { get; init; }

    public static SavedAddressAnswer Of(SavedAddress address) => new()
    {
        Id = address.Id,
        Type = address.Type,
        Place = address.Place,
        Description = address.Description,
        CreatedAt = address.CreatedAt,
        ChangedAt = address.ChangedAt,
    };
}

internal sealed class SavedAddressesAnswer
{
    /// <summary>The home, the work, then the others, the newest first.</summary>
    public required IReadOnlyList<SavedAddressAnswer> Items { get; init; }
}

/// <summary>The saved addresses of the caller (F-03 section 7).</summary>
internal static class SavedAddressEndpoints
{
    public static void MapSavedAddresses(this IEndpointRouteBuilder endpoints)
    {
        var addresses = endpoints.MapApi().MapGroup(ApiRoutes.Rider + "/saved-addresses");

        addresses.MapGet("", async (IRequestContext request, SavedAddresses saved, CancellationToken cancellationToken) =>
                TypedResults.Ok(new SavedAddressesAnswer
                {
                    Items = [.. (await saved.ListAsync(request.RequireCaller(), cancellationToken)).Select(SavedAddressAnswer.Of)],
                }))
            .WithName("ListSavedAddresses")
            .WithSummary("The saved addresses of the caller: the home, the work, then the others, the newest first. All of them at once.");

        addresses.MapPost("", async (
                SaveAddressBody body, IRequestContext request, SavedAddresses saved, CancellationToken cancellationToken) =>
            {
                // A body can say null in place of a point.
                new Validation().Require(body.Place is not null, "place", FieldError.Required).ThrowIfAny();
                return TypedResults.Ok(SavedAddressAnswer.Of(await saved.SaveAsync(
                    request.RequireCaller(), body.Id, body.Type, body.Place!, body.Description, cancellationToken)));
            })
            .WithName("SaveAddress")
            .WithSummary("Keeps an address. An identifier that the caller has already changes nothing, and answers with the address as it stands.");

        addresses.MapPatch("/{id:guid}", async (
                Guid id, ChangeSavedAddressBody body, IRequestContext request, SavedAddresses saved, CancellationToken cancellationToken) =>
                TypedResults.Ok(SavedAddressAnswer.Of(await saved.ChangeAsync(
                    request.RequireCaller(), id, new() { Type = body.Type, Place = body.Place, Description = body.Description }, cancellationToken))))
            .WithName("ChangeSavedAddress")
            .WithSummary("Changes the type, the place or the description of a saved address, or more than one of them.");

        addresses.MapDelete("/{id:guid}", async (
                Guid id, IRequestContext request, SavedAddresses saved, CancellationToken cancellationToken) =>
            {
                await saved.DeleteAsync(request.RequireCaller(), id, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("DeleteSavedAddress")
            .WithSummary("Deletes a saved address. One that is gone answers `common.not_found`.");
    }
}
