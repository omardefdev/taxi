using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

/// <summary>The terms of use and the privacy policy (C-06).</summary>
internal static class DocumentEndpoints
{
    public static void MapDocuments(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapApi().MapGet(ApiRoutes.Public + "/documents/{type}", async (
                string type, IRequestContext request, Documents documents, CancellationToken cancellationToken) =>
                TypedResults.Ok(await documents.GetAsync(TypeOf(type), request.Language, cancellationToken)))
            .WithName("GetDocument")
            .WithSummary("The version in force of the terms of use (terms) or of the privacy policy (privacy-policy), in the language of the request.");
    }

    /// <summary>In a path a document has the form of a path. The database and the answers have its name.</summary>
    private static DocumentType TypeOf(string text) => text switch
    {
        "terms" => DocumentType.Terms,
        "privacy-policy" => DocumentType.PrivacyPolicy,
        _ => throw new AppException(CommonErrors.NotFound),
    };
}
