using Taxi.Shared.Settings;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>Deletes the notifications that a list no longer keeps (F-12 BR-4), and the rows of offers, which no list ever had.</summary>
internal sealed class NotificationRemoval(INotificationStore store, ISettings settings, TimeProvider clock)
{
    /// <summary>The push of an offer ends within a minute. A day is enough to look at what became of it.</summary>
    public static readonly TimeSpan OfferLife = TimeSpan.FromDays(1);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await store.DeleteBeforeAsync(
            isListed: true, now.AddDays(-await settings.GetAsync(MessagingSettings.InboxDays, cancellationToken)), cancellationToken);
        await store.DeleteBeforeAsync(isListed: false, now - OfferLife, cancellationToken);
    }
}
