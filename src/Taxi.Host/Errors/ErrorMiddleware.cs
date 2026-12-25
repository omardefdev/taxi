using System.Text.Json;
using Taxi.Host.Panel;
using Taxi.Persistence;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Realtime;

namespace Taxi.Host.Errors;

/// <summary>
/// Turns every failure into an answer: the error of a module, a request that cannot be read, an empty
/// answer of the framework such as 404 and 405, a database that is away, and an exception that nobody
/// expected. Under <c>/api</c> and at the hubs of the apps it is a problem document, and under
/// <c>/admin</c> a page. Other paths are left alone.
/// </summary>
internal sealed partial class ErrorMiddleware(
    RequestDelegate next, ProblemWriter problems, PanelErrorWriter pages, IHostApplicationLifetime lifetime, ILogger<ErrorMiddleware> logger)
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

    /// <summary>About as long as a release needs until the next server answers. The proxy says the same in between.</summary>
    private static readonly TimeSpan PauseOfAStop = TimeSpan.FromSeconds(5);

    public Task InvokeAsync(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) || RealtimeRoutes.Contains(context.Request.Path)
            ? RunAsync(context, problems)
        : PanelRoutes.Contains(context.Request.Path) ? RunAsync(context, pages)
        : next(context);

    private async Task RunAsync(HttpContext context, IErrorWriter writer)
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
        catch (OperationCanceledException) when (lifetime.ApplicationStopping.IsCancellationRequested)
        {
            // The signal of a stop ends the reading of a body that is still on its way. Nothing was done with
            // the request, so the app sends it again to the server that comes next.
            context.Response.Clear();
            await writer.WriteAsync(context, new AppException(CommonErrors.TemporarilyUnavailable) { RetryAfter = PauseOfAStop });
            return;
        }
        catch (AppException failure)
        {
            context.Response.Clear();
            await writer.WriteAsync(context, failure);
            return;
        }
        catch (BadHttpRequestException failure)
        {
            context.Response.Clear();
            await WriteUnreadableAsync(context, writer, failure);
            return;
        }
#pragma warning disable CA1031 // The last stop: nothing of an unexpected failure may leave the server.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            context.Response.Clear();
            await WriteUnexpectedAsync(context, writer, failure);
            return;
        }

        if (IsEmptyFailure(context.Response))
        {
            await writer.WriteAsync(context, new AppException(CodeOf(context.Response.StatusCode)));
        }
    }

    /// <summary>The message of such an exception repeats the input, so it goes neither to the app nor to the log.</summary>
    private static Task WriteUnreadableAsync(HttpContext context, IErrorWriter writer, BadHttpRequestException failure)
    {
        var code = CodeOf(failure.StatusCode);
        return code == CommonErrors.ValidationFailed && failure.InnerException is JsonException { Path: { } path }
            ? writer.WriteAsync(context, Validation.Failure(FieldOf(path), FieldError.Malformed))
            : writer.WriteAsync(context, new AppException(code));
    }

    private Task WriteUnexpectedAsync(HttpContext context, IErrorWriter writer, Exception failure)
    {
        if (DatabaseFailures.IsTemporary(failure))
        {
            LogDatabaseAway(logger, failure);
            return writer.WriteAsync(context, new AppException(CommonErrors.TemporarilyUnavailable));
        }

        LogUnexpected(logger, failure);
        return writer.WriteAsync(context, new AppException(CommonErrors.UnexpectedError));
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
