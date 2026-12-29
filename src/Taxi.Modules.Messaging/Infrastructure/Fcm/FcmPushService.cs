using System.Globalization;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Shared.Identity;
using Taxi.Shared.Services;

namespace Taxi.Modules.Messaging.Infrastructure.Fcm;

/// <summary>What the push service refuses.</summary>
internal enum FcmRefused
{
    /// <summary>Our key, or its right to send for this project.</summary>
    Key,

    /// <summary>The message. That is a mistake of this program.</summary>
    Message,
}

/// <summary>
/// Hands a push over to Firebase Cloud Messaging and turns each documented answer into one of our results (PLAN-19
/// sections 3.8 and 3.10). After several failures in a row it is not asked for a while.
/// </summary>
internal sealed partial class FcmPushService(
    ServiceAccount account, FcmAccess access, FcmCalls calls, TimeProvider clock, ILogger<FcmPushService> logger) : IPushService
{
    /// <summary>The longest wait for one push, with the access token that it needs.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The documentation asks for this pause after "too many" when the answer names none.</summary>
    public static readonly TimeSpan PauseAfterTooMany = TimeSpan.FromSeconds(60);

    private readonly ServicePause _pause = new(clock);

    public bool IsThere => true;

    public async Task<PushAnswer> HandOverAsync(PushMessage push, PushAddress address, CancellationToken cancellationToken)
    {
        if (_pause.Begin() is not { } call)
        {
            return new(PushResult.Busy, ServicePause.Length);
        }

        using var inTime = new CancellationTokenSource(Patience, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(inTime.Token, cancellationToken);
        PushAnswer? answer;
        int? status = null;
        try
        {
            (answer, status) = await AskAsync(push, address, ending.Token);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _pause.Abandoned(call);
            // The one of the client could name the question.
            throw new OperationCanceledException(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            answer = null;
        }

        if (answer is { } known)
        {
            _pause.Succeeded();
            return known;
        }

        LogFailed(logger, status, _pause.Failed(call));
        return new(PushResult.Busy);
    }

    /// <summary>The answer is null when the service failed, and not only refused.</summary>
    private async Task<(PushAnswer? Answer, int? Status)> AskAsync(PushMessage push, PushAddress address, CancellationToken cancellationToken)
    {
        var message = Write(push, address, clock.GetUtcNow());
        string? refused = null;
        while (true)
        {
            var token = await access.GetAsync(refused, cancellationToken);
            if (token.Body is not { } accessToken)
            {
                return (token.Status is >= 400 and < 500 and not 429 ? RefuseKey(token.Status) : Later(token.Status, token.Pause), token.Status);
            }

            var answer = await calls.SendAsync(account.Project, accessToken, message, cancellationToken);
            if (answer.Status == 401 && answer.Refusal?.Code is null && refused is null)
            {
                // The access token can end before its time. A new one is asked for once.
                refused = accessToken;
                continue;
            }

            return (Read(push, answer), answer.Status);
        }
    }

    private PushAnswer? Read(PushMessage push, FcmAnswer<FcmReceipt> answer) => (answer.Status, answer.Refusal?.Code) switch
    {
        (200, _) => answer.Body is null ? null : new(PushResult.Taken),
        (404, "UNREGISTERED") or (403, "SENDER_ID_MISMATCH") => new(PushResult.Gone),
        // The push token is wrong. When a detail names a field, the message is, and the phone keeps its push token.
        (400, "INVALID_ARGUMENT") when !answer.Refusal!.NamesField => new(PushResult.Gone),
        (401 or 403, _) => RefuseKey(answer.Status),
        (null or 429 or >= 500, _) => Later(answer.Status, answer.Pause),
        _ => RefuseMessage(push, answer.Status),
    };

    private static PushAnswer? Later(int? status, TimeSpan? pause) => (status, pause) switch
    {
        // The service works. It has only too much to do.
        (429, _) => new(PushResult.Busy, pause ?? PauseAfterTooMany),
        (_, { } named) => new(PushResult.Busy, named),
        _ => null,
    };

    private PushAnswer RefuseKey(int? status)
    {
        LogRefused(logger, FcmRefused.Key, null, status);
        return new(PushResult.Refused);
    }

    private PushAnswer RefuseMessage(PushMessage push, int? status)
    {
        LogRefused(logger, FcmRefused.Message, push.Kind, status);
        return new(PushResult.Refused);
    }

    /// <summary>
    /// The message of the documentation. A phone shows it by itself, also while the app is closed: it has the text, the
    /// channel, and a name with which a newer push takes the place of an older one. The app reads the rest.
    /// </summary>
    internal static IReadOnlyDictionary<string, object> Write(PushMessage push, PushAddress address, DateTimeOffset now)
    {
        var data = new Dictionary<string, string> { ["notificationId"] = push.NotificationId.ToString(), ["kind"] = push.Kind };
        if (push.TripId is { } trip)
        {
            data["tripId"] = trip.ToString();
        }

        if (push.OfferId is { } offer)
        {
            data["offerId"] = offer.ToString();
            data["deadline"] = push.EndsAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        }

        // Whole seconds, and never more than are left. With none the service delivers it now or not at all.
        var left = Math.Max(0, (long)(push.EndsAt - now).TotalSeconds);
        return new Dictionary<string, object>
        {
            ["message"] = new Dictionary<string, object>
            {
                ["fid"] = address.Token,
                ["notification"] = new Dictionary<string, string> { ["body"] = push.Text },
                ["data"] = data,
                ["android"] = new Dictionary<string, object>
                {
                    ["priority"] = "HIGH",
                    ["ttl"] = string.Create(CultureInfo.InvariantCulture, $"{left}s"),
                    ["notification"] = new Dictionary<string, string> { ["channel_id"] = push.Channel, ["tag"] = push.Name },
                },
            },
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The push service failed, status {Status}. Failures in a row: {Failures}")]
    private static partial void LogFailed(ILogger logger, int? status, int failures);

    [LoggerMessage(Level = LogLevel.Error, Message = "The push service refuses the {Refused} of a push {Kind}, status {Status}. This push is not tried again")]
    private static partial void LogRefused(ILogger logger, FcmRefused refused, string? kind, int? status);
}
