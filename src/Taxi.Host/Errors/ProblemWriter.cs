using System.Globalization;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Taxi.Host.Requests;
using Taxi.Shared.Errors;

namespace Taxi.Host.Errors;

/// <summary>Writes the answer to a failure, in the form that its reader understands.</summary>
internal interface IErrorWriter
{
    /// <summary>The answer has not started, and it is empty.</summary>
    Task WriteAsync(HttpContext context, AppException failure);
}

/// <summary>The one place that writes a problem document.</summary>
internal sealed class ProblemWriter(IOptions<JsonOptions> json) : IErrorWriter
{
    public Task WriteAsync(HttpContext context, ErrorCode error) => WriteAsync(context, Describe(context, error));

    public Task WriteAsync(HttpContext context, AppException failure)
    {
        var language = context.RequestServices.GetRequiredService<RequestContext>().Language;
        if (failure.RetryAfter is { } pause)
        {
            context.Response.Headers.RetryAfter = Math.Ceiling(pause.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return WriteAsync(context, Describe(context, failure.Error) with
        {
            AttemptsLeft = failure.AttemptsLeft,
            DistanceMetres = failure.DistanceMetres,
            Errors = failure.Fields?.ToDictionary(
                field => field.Key,
                IReadOnlyList<ProblemField> (field) => [.. field.Value.Select(error => new ProblemField(error.Code, error.Message.In(language)))],
                StringComparer.Ordinal),
        });
    }

    /// <summary>The document of a code, for a caller that adds a member before it writes.</summary>
    public static ProblemDocument Describe(HttpContext context, ErrorCode error)
    {
        var language = context.RequestServices.GetRequiredService<RequestContext>().Language;
        return new()
        {
            Type = "urn:taxi:error:" + error.Code,
            Title = error.Title.In(language),
            Status = error.Status,
            Detail = error.Detail.In(language),
            Code = error.Code,
            TraceId = TraceIds.Current ?? context.TraceIdentifier,
        };
    }

    public Task WriteAsync(HttpContext context, ProblemDocument problem)
    {
        context.Response.StatusCode = problem.Status;
        if (problem.Status == StatusCodes.Status401Unauthorized)
        {
            // HTTP asks for it with every 401 (RFC 9110).
            context.Response.Headers.WWWAuthenticate = CallerMiddleware.Scheme;
        }

        return context.Response.WriteAsJsonAsync(
            problem, json.Value.SerializerOptions, ProblemDocument.MediaType, context.RequestAborted);
    }
}
