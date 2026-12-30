using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Identity;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>
/// One round that does what is due: the second step of a notification, and the third one right after it (PLAN-19
/// section 3.4). Several servers may run it at one moment, because each notification is taken by one of them.
/// </summary>
internal sealed partial class NotificationRound(
    IServiceScopeFactory scopes, INotificationStore store, TimeProvider clock, ILogger<NotificationRound> logger)
{
    /// <summary>So many notifications go on side by side in one server.</summary>
    public const int SideBySide = 10;

    /// <summary>
    /// So long a notification belongs to the server that took it. It is longer than every question of one step together.
    /// When that server stops in the middle, another one goes on after it.
    /// </summary>
    public static readonly TimeSpan Lease = TimeSpan.FromSeconds(60);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        // Mostly nothing is due, and then this is the only question to the database.
        if (await TakeAsync(store, cancellationToken) is not { } first)
        {
            return;
        }

        await Task.WhenAll(Enumerable.Range(0, SideBySide).Select(place => GoOnAsync(place == 0 ? first : null, cancellationToken)));
    }

    private async Task GoOnAsync(Notification? taken, CancellationToken cancellationToken)
    {
        while (true)
        {
            await using var scope = scopes.CreateAsyncScope();
            taken ??= await TakeAsync(scope.ServiceProvider.GetRequiredService<INotificationStore>(), cancellationToken);
            if (taken is null)
            {
                return;
            }

            try
            {
                await scope.ServiceProvider.GetRequiredService<NotificationSteps>().AdvanceAsync(taken, cancellationToken);
            }
#pragma warning disable CA1031 // It is due again when its time with this server is over. The others go on.
            catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                // The kind alone: the text of a failure could repeat what somebody asked with.
                LogFailed(logger, taken.Kind, failure.GetType().Name);
            }

            taken = null;
        }
    }

    private Task<Notification?> TakeAsync(INotificationStore from, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return from.TakeNextAsync(now, now + Lease, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A notification {Kind} could not go on ({Failure}). It is tried again later")]
    private static partial void LogFailed(ILogger logger, string kind, string failure);
}

/// <summary>
/// Advances one notification that is due. Nothing of the database is open while another module or a push service is asked,
/// and the result counts for the notification as it is then: an app can have received it meanwhile.
/// </summary>
internal sealed partial class NotificationSteps(
    INotificationStore store,
    IPushService pushes,
    ISmsProvider sms,
    IAccountContacts accounts,
    IOfferFacts offers,
    Questions questions,
    ISettings settings,
    TimeProvider clock,
    ILogger<NotificationSteps> logger)
{
    /// <summary>After so long somebody who could not answer is asked again.</summary>
    public static readonly TimeSpan SoonAgain = TimeSpan.FromSeconds(2);

    /// <summary>The first pause between two tries of a push. The documentation of FCM asks for ten seconds at least.</summary>
    public static readonly TimeSpan FirstPause = TimeSpan.FromSeconds(10);

    /// <summary>The longest pause between two tries.</summary>
    public static readonly TimeSpan LongestPause = TimeSpan.FromMinutes(5);

    public async Task AdvanceAsync(Notification taken, CancellationToken cancellationToken)
    {
        if (taken.HasEnded(clock.GetUtcNow()))
        {
            await EndAsync(taken, PushState.Failed, cancellationToken);
            return;
        }

        if (taken.OfferId is { } offer && !await IsStillOfferedAsync(taken, offer, cancellationToken))
        {
            return;
        }

        var contact = await questions.AskAsync(
            "the account", ending => accounts.FindAsync(taken.AccountKind, taken.AccountId, ending), cancellationToken);
        if (contact is { HasFailed: false, Value: null })
        {
            // The rider deleted the account, and an event of a trip came after that. The list is gone, and it stays so.
            await store.DeleteAllAsync(new(taken.AccountKind, taken.AccountId), cancellationToken);
            return;
        }

        var mayPush = pushes.IsThere && await settings.GetAsync(FeatureFlags.Push, cancellationToken);
        var maySms = taken.Tries == 0
            && NotificationKinds.Find(taken.Kind) is { MayFollowBySms: true }
            && (await settings.GetAsync(MessagingSettings.SmsEvents, cancellationToken)).Contains(taken.Kind, StringComparer.Ordinal);
        if (!mayPush && !maySms)
        {
            await EndAsync(taken, PushState.Impossible, cancellationToken);
            return;
        }

        var addresses = mayPush
            ? await questions.AskAsync(
                "the push tokens", async ending => await accounts.ListPushAddressesAsync(taken.AccountKind, taken.AccountId, ending), cancellationToken)
            : Reply<IReadOnlyList<PushAddress>>.Of([]);
        if (contact.HasFailed || addresses.HasFailed)
        {
            await store.ChangeAsync(taken.Id, notification => notification.LookAgain(clock.GetUtcNow() + SoonAgain), cancellationToken);
            return;
        }

        var goesBySms = await PushAsync(taken, contact.Value!, addresses.Value!, maySms, cancellationToken);
        if (goesBySms)
        {
            await SendSmsAsync(taken, contact.Value!, cancellationToken);
        }
    }

    /// <summary>The app of a driver has the offer when it has read its card. An offer that ended says nothing more.</summary>
    private async Task<bool> IsStillOfferedAsync(Notification taken, Guid offer, CancellationToken cancellationToken)
    {
        var standing = await questions.AskAsync("the offer", ending => offers.FindStandingAsync(offer, ending), cancellationToken);
        if (!standing.HasFailed && standing.Value is { IsWaiting: true, WasReceived: false })
        {
            return true;
        }

        await store.ChangeAsync(
            taken.Id,
            notification =>
            {
                if (standing.HasFailed)
                {
                    notification.LookAgain(clock.GetUtcNow() + SoonAgain);
                }
                else if (standing.Value is { WasReceived: true })
                {
                    notification.Receive(clock.GetUtcNow());
                }
                else
                {
                    notification.End(PushState.Failed);
                }
            },
            cancellationToken);
        return false;
    }

    /// <summary>The second step.</summary>
    /// <returns>Whether the third one follows it now. It is noted then, so it never comes twice.</returns>
    private async Task<bool> PushAsync(
        Notification taken, AccountContact person, IReadOnlyList<PushAddress> addresses, bool maySms, CancellationToken cancellationToken)
    {
        var push = new PushMessage
        {
            NotificationId = taken.Id,
            Kind = taken.Kind,
            Reader = taken.AccountKind,
            Text = taken.PushText.In(person.Language),
            TripId = taken.TripId,
            OfferId = taken.OfferId,
            EndsAt = taken.PushEndsAt!.Value,
        };
        var open = addresses.Where(address => !taken.DoneDevices.Contains(address.DeviceId)).ToList();
        var answers = await Task.WhenAll(open.Select(address => pushes.HandOverAsync(push, address, cancellationToken)));
        foreach (var gone in open.Where((_, place) => answers[place].Result == PushResult.Gone))
        {
            await questions.AskAsync<object>(
                "forgetting a push token",
                async ending =>
                {
                    await accounts.ForgetAsync(gone, ending);
                    return null;
                },
                cancellationToken);
        }

        var now = clock.GetUtcNow();
        var wasTaken = answers.Any(answer => answer.Result == PushResult.Taken);
        var goesBySms = false;
        await store.ChangeAsync(
            taken.Id,
            notification =>
            {
                notification.Note(
                    wasTaken,
                    [.. open.Where((_, place) => answers[place].Result != PushResult.Busy).Select(address => address.DeviceId)],
                    NextTry(taken, answers, now),
                    answers.All(answer => answer.Result == PushResult.Gone) ? PushState.Impossible : PushState.Failed);
                goesBySms = maySms && !wasTaken && notification.TakeSms(now);
            },
            cancellationToken);
        return goesBySms;
    }

    /// <summary>When the phones are tried again whose service was busy, or null when the push would be over by then.</summary>
    private static DateTimeOffset? NextTry(Notification taken, PushAnswer[] answers, DateTimeOffset now)
    {
        var busy = answers.Where(answer => answer.Result == PushResult.Busy).ToList();
        if (busy.Count == 0)
        {
            return null;
        }

        var pause = PauseAfter(taken);
        var next = now + busy.Aggregate(pause, (longest, answer) => answer.Pause > longest ? answer.Pause.Value : longest);
        return taken.HasEnded(next) ? null : next;
    }

    /// <summary>
    /// Each pause is twice as long as the one before. Up to a quarter comes on top, another one for each notification, so
    /// that the pushes of a bad moment do not all come back together.
    /// </summary>
    internal static TimeSpan PauseAfter(Notification taken)
    {
        var pause = FirstPause * Math.Pow(2, Math.Min(taken.Tries, 10));
        var share = taken.Id.ToByteArray()[^1] / 255.0 / 4;
        return (pause < LongestPause ? pause : LongestPause) * (1 + share);
    }

    /// <summary>The third step. The text is the one of the list. A provider that fails holds nothing back, and nobody tries again.</summary>
    private async Task SendSmsAsync(Notification taken, AccountContact person, CancellationToken cancellationToken)
    {
        try
        {
            await sms.DeliverAsync(new(taken.Kind, person.Phone, taken.Text.In(person.Language)), cancellationToken);
        }
#pragma warning disable CA1031 // It was noted as sent, because a message cannot be taken back. The list has the notification.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogNoSms(logger, taken.Kind, failure.GetType().Name);
        }
    }

    private Task EndAsync(Notification taken, PushState state, CancellationToken cancellationToken) =>
        store.ChangeAsync(taken.Id, notification => notification.End(state), cancellationToken);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The provider of SMS did not take a notification {Kind} ({Failure})")]
    private static partial void LogNoSms(ILogger logger, string kind, string failure);
}
