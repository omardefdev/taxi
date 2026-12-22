using System.Text.Json;
using Taxi.Persistence;
using Taxi.Shared.Errors;

namespace Taxi.Host.Errors;

/// <summary>
/// Turns every failure under <c>/api</c> into a problem document: the error of a module, a request
/// that cannot be read, an empty answer of the framework such as 404 and 405, a database that is
/// away, and an exception that nobody expected. Other paths, such as pages, are left alone.
/// </summary>
internal sealed partial class ErrorMiddleware(RequestDelegate next, ProblemWriter problems, ILogger<ErrorMiddleware> logger)
{
    private static readonly Dictionary<int, ErrorCode> CodeOfStatus = new()
    {
        [StatusCodes.Status400BadRequest] = CommonErrors.ValidationFailed,
        [StatusCodes.Status403Forbidden] = CommonErrors.PermissionDenied,
        [StatusCodes.Status404NotFound] = CommonErrors.NotFound,
        [StatusCodes.Status405MethodNotAllowed] = CommonErrors.MethodNotAllowed,
        [StatusCodes.Status413PayloadTooLarge] = CommonErrors.PayloadTooLarge,
        [StatusCodes.Status415UnsupportedMediaType] = CommonErrors.UnsupportedMediaType,
        [StatusCodes.Status429TooManyRequests] = CommonErrors.RateLimited,
        [StatusCodes.Status503ServiceUnavailable] = CommonErrors.TemporarilyUnavailable,
    };

    public Task InvokeAsync(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ? RunAsync(context) : next(context);

    private async Task RunAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception) when (context.Response.HasStarted)
        {
            // The status is on its way already. The server ends the connection, and the app sees a broken answer.
            throw;
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return;
        }
        catch (AppException failure)
        {
            context.Response.Clear();
            await problems.WriteAsync(context, failure);
            return;
        }
        catch (BadHttpRequestException failure)
        {
            context.Response.Clear();
            await WriteUnreadableAsync(context, failure);
            return;
        }
#pragma warning disable CA1031 // The last stop: nothing of an unexpected failure may leave the server.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            context.Response.Clear();
            await WriteUnexpectedAsync(context, failure);
            return;
        }

        if (IsEmptyFailure(context.Response))
        {
            await problems.WriteAsync(context, CodeOf(context.Response.StatusCode));
        }
    }

    /// <summary>The message of such an exception repeats the input, so it goes neither to the app nor to the log.</summary>
    private Task WriteUnreadableAsync(HttpContext context, BadHttpRequestException failure)
    {
        var code = CodeOf(failure.StatusCode);
        return code == CommonErrors.ValidationFailed && failure.InnerException is JsonException { Path: { } path }
            ? problems.WriteAsync(context, Validation.Failure(FieldOf(path), FieldError.Malformed))
            : problems.WriteAsync(context, code);
    }

    private Task WriteUnexpectedAsync(HttpContext context, Exception failure)
    {
        if (DatabaseFailures.IsTemporary(failure))
        {
            LogDatabaseAway(logger, failure);
            return problems.WriteAsync(context, CommonErrors.TemporarilyUnavailable);
        }

        LogUnexpected(logger, failure);
        return problems.WriteAsync(context, CommonErrors.UnexpectedError);
    }

    /// <summary>From <c>$.pickup.lat</c> to <c>pickup.lat</c>. The whole body is <c>body</c>.</summary>
    private static string FieldOf(string path) => path.StartsWith("$.", StringComparison.Ordinal) ? path[2..] : "body";

    private static bool IsEmptyFailure(HttpResponse response) =>
        response is { HasStarted: false, StatusCode: >= 400, ContentType: null, ContentLength: null or 0 };

    private static ErrorCode CodeOf(int status) =>
        CodeOfStatus.TryGetValue(status, out var code) ? code
        : status < 500 ? CommonErrors.ValidationFailed
        : CommonErrors.UnexpectedError;

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected failure")]
    private static partial void LogUnexpected(ILogger logger, Exception failure);

    [LoggerMessage(Level = LogLevel.Error, Message = "The database does not answer")]
    private static partial void LogDatabaseAway(ILogger logger, Exception failure);
}
