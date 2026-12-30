using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

// The bodies are no records: a record would write a number or a code into every log line that names it.

internal sealed class DeleteAccountBody
{
    [Required]
    public string Code { get; init; } = "";
}

internal sealed class RequestDeletionCodeBody
{
    /// <summary>In the form +963944123456, or as people write it: 0944123456.</summary>
    [Required]
    public string Phone { get; init; } = "";
}

internal sealed class DeleteAccountOfNumberBody
{
    [Required]
    public string Phone { get; init; } = "";

    [Required]
    public string Code { get; init; } = "";
}

/// <summary>The two ways in which a rider deletes the account: with a session, and with the number alone (F-12.2).</summary>
internal static class AccountDeletionEndpoints
{
    public static void MapAccountDeletion(this IEndpointRouteBuilder endpoints)
    {
        var rider = endpoints.MapApi().MapGroup(ApiRoutes.Rider + "/account/deletion").OpenWhileRegistering();

        rider.MapPost("/code", async (IRequestContext request, CodeRequests codes, CancellationToken cancellationToken) =>
                TypedResults.Ok(await codes.SendForDeletionAsync(request.RequireCaller(), request.Language, cancellationToken)))
            .WithName("RequestDeletionCode")
            .WithSummary("Sends a deletion code by SMS to the number of the own account.");

        rider.MapPost("", async (
                DeleteAccountBody body, IRequestContext request, AccountDeletion deletion, CancellationToken cancellationToken) =>
            {
                await deletion.DeleteAsync(request.RequireCaller(), body.Code, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("DeleteAccount")
            .WithSummary("Deletes the own account for good. The name and the number go, and the trips and the invoices stay without them.");

        var number = endpoints.MapApi().MapGroup(ApiRoutes.Auth + "/account-deletion");

        number.MapPost("/code", async (
                RequestDeletionCodeBody body, IRequestContext request, CodeRequests codes, CancellationToken cancellationToken) =>
            {
                RequireRiderApp(request);
                return TypedResults.Ok(await codes.SendForDeletionAsync(body.Phone, request.Language, cancellationToken));
            })
            .WithName("RequestDeletionCodeOfNumber")
            .WithSummary("Sends a deletion code by SMS, for a rider without a session. The answer does not say whether a rider has the number.");

        number.MapPost("", async (
                DeleteAccountOfNumberBody body, IRequestContext request, AccountDeletion deletion, CancellationToken cancellationToken) =>
            {
                RequireRiderApp(request);
                await deletion.DeleteAsync(body.Phone, body.Code, cancellationToken);
                return TypedResults.NoContent();
            })
            .WithName("DeleteAccountOfNumber")
            .WithSummary("Deletes the rider account of a number for good, also one that staff blocked.");
    }

    /// <summary>Only a rider deletes the account. For the app of a driver these paths do not exist (RL-6).</summary>
    private static void RequireRiderApp(IRequestContext request)
    {
        if (request.RequireApp().App != AppKind.Rider)
        {
            throw new AppException(CommonErrors.NotFound);
        }
    }
}
