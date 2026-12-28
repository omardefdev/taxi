using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>The list of one person (F-12 BR-3). An app that reads it has received what it reads (PLAN-19 section 3.5).</summary>
internal sealed class NotificationLists(INotificationStore store, TimeProvider clock)
{
    public async Task<(CursorPage<Notification> Page, int Unread)> ReadAsync(
        Person person, CursorRequest request, CancellationToken cancellationToken)
    {
        var page = request.PageOf(await store.ListAsync(person, request, cancellationToken), notification => notification.Id);
        // A reading that finds nothing new writes nothing.
        var fresh = page.Items.Where(notification => notification.ReceivedAt is null).Select(notification => notification.Id).ToList();
        if (fresh.Count > 0)
        {
            await store.ReceiveAsync(fresh, clock.GetUtcNow(), cancellationToken);
        }

        return (page, await store.CountUnreadAsync(person, cancellationToken));
    }

    /// <summary>The person has read everything up to a notification of his list.</summary>
    /// <returns>How many are still unread, such as one that came meanwhile.</returns>
    public async Task<int> ReadUpToAsync(Person person, Guid upTo, CancellationToken cancellationToken)
    {
        if (!await store.IsInListAsync(person, upTo, cancellationToken))
        {
            throw new AppException(CommonErrors.NotFound);
        }

        await store.ReadUpToAsync(person, upTo, clock.GetUtcNow(), cancellationToken);
        return await store.CountUnreadAsync(person, cancellationToken);
    }
}
