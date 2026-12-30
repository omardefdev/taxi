using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

internal sealed class AcceptDocumentBody
{
    public required DocumentType Type { get; init; }

    /// <summary>The number of the version that the app showed.</summary>
    public required int Number { get; init; }
}

/// <summary>The terms of use and the privacy policy, and their acceptance by a rider (C-06).</summary>
internal static class DocumentEndpoints
{
    public static void MapDocuments(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapApi().MapGet(ApiRoutes.Public + "/documents/{type}", async (
                string type, IRequestContext request, Documents documents, CancellationToken cancellationToken) =>
                TypedResults.Ok(await documents.GetAsync(TypeOf(type), request.Language, cancellationToken)))
            .WithName("GetDocument")
            .WithSummary("The version in force of the terms of use (terms) or of the privacy policy (privacy-policy), in the language of the request.");

        var rider = endpoints.MapApi().MapGroup(ApiRoutes.Rider).OpenWhileRegistering();

        rider.MapGet("/consents", async (IRequestContext request, Consents consents, CancellationToken cancellationToken) =>
                TypedResults.Ok(await consents.GetAsync(request.RequireCaller(), cancellationToken)))
            .WithName("GetRiderConsents")
            .WithSummary("For each document the version in force, and whether this rider accepted it.");

        rider.MapPost("/consents", async (
                AcceptDocumentBody body, IRequestContext request, Consents consents, CancellationToken cancellationToken) =>
                TypedResults.Ok(await consents.AcceptAsync(request.RequireCaller(), body.Type, body.Number, cancellationToken)))
            .WithName("AcceptDocument")
            .WithSummary("Accepts the version of a document that the app showed. The last missing acceptance finishes the registration of a rider with a name.");
    }

    /// <summary>In a path a document has the form of a path. The database and the answers have its name.</summary>
    private static DocumentType TypeOf(string text) => text switch
    {
        "terms" => DocumentType.Terms,
        "privacy-policy" => DocumentType.PrivacyPolicy,
        _ => throw new AppException(CommonErrors.NotFound),
    };
}
