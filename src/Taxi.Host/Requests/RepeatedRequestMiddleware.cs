using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Host.Requests;

/// <summary>
/// The first two checks of a request with a key (PLAN-16 section 3.5): the header, and whether the key is new.
/// It runs before the body is read into its type, so a repeat is answered whatever the body says, and a key
/// that came with another body is refused before that body is.
/// </summary>
internal sealed class RepeatedRequestMiddleware(RequestDelegate next)
{
    /// <summary>Far more than a request with a key needs. The hash of the body reads it into the memory.</summary>
    public const int LargestBody = 16 * 1024;

    public async Task InvokeAsync(HttpContext context, RequestContext request, IServiceProvider services)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<RequiredIdempotencyKey>() is not { } mark)
        {
            await next(context);
            return;
        }

        var key = KeyOf(context.Request);
        var body = await ReadBodyAsync(context.Request, context.RequestAborted);
        context.Request.Body = new MemoryStream(body, writable: false);
        request.Repeatable = new()
        {
            Module = mark.Module,
            AccountId = request.RequireCaller().AccountId,
            Path = context.Request.Path.Value!.TrimEnd('/').ToLowerInvariant(),
            Key = key,
            BodyHash = JsonBody.HashOf(body),
        };
        if (await services.GetRequiredService<IKeptAnswers>().FindAsync(request.Repeatable, context.RequestAborted) is { } first)
        {
            await first.ExecuteAsync(context);
            return;
        }

        await next(context);
    }

    private static Guid KeyOf(HttpRequest request)
    {
        var header = request.Headers[IdempotencyRules.HeaderName];
        if (string.IsNullOrWhiteSpace(header.ToString()))
        {
            throw new AppException(CommonErrors.IdempotencyKeyRequired);
        }

        return Guid.TryParseExact(header.ToString(), "D", out var key) && key != Guid.Empty
            ? key
            : throw Validation.Failure(IdempotencyRules.HeaderName, FieldError.Malformed);
    }

    private static async Task<byte[]> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        // One byte more than the limit tells a body at the limit from a larger one.
        var buffer = new byte[LargestBody + 1];
        var length = 0;
        int read;
        while (length < buffer.Length && (read = await request.Body.ReadAsync(buffer.AsMemory(length), cancellationToken)) > 0)
        {
            length += read;
        }

        return length <= LargestBody ? buffer[..length] : throw new AppException(CommonErrors.PayloadTooLarge);
    }
}
