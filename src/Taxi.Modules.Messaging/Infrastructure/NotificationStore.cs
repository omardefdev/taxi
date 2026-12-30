using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Api;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>Keeps the notifications in <c>messaging.notifications</c>.</summary>
internal sealed class NotificationStore(MessagingDbContext context) : INotificationStore
{
    public Task<bool> HasAsync(Guid eventId, Person person, string kind, CancellationToken cancellationToken) =>
        context.Notifications.AnyAsync(
            row => row.EventId == eventId && row.AccountKind == person.Kind && row.AccountId == person.AccountId && row.Kind == kind,
            cancellationToken);

    public void Add(Notification notification) => context.Notifications.Add(notification);

    public async Task<Notification?> TakeNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) =>
        // One statement, so nothing stays locked. A row that another server takes at this moment is passed over.
        (await context.Notifications.FromSql(
            $"""
            UPDATE messaging.notifications SET due_at = {until.ToUniversalTime()}
            WHERE id = (
                SELECT id FROM messaging.notifications WHERE due_at <= {now.ToUniversalTime()}
                ORDER BY due_at LIMIT 1 FOR UPDATE SKIP LOCKED)
            RETURNING *
            """).AsNoTracking().ToListAsync(cancellationToken)).SingleOrDefault();

    public async Task ChangeAsync(Guid id, Action<Notification> change, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var row = (await context.Notifications.FromSql($"SELECT * FROM messaging.notifications WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();
        if (row is not null)
        {
            change(row);
            await context.SaveChangesAsync(cancellationToken);
            context.Entry(row).State = EntityState.Detached;
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Notification>> ListAsync(Person person, CursorRequest request, CancellationToken cancellationToken)
    {
        var list = ListOf(person).AsNoTracking();
        if (request.After is { } after)
        {
            list = list.Where(row => row.Id < after);
        }

        return await list.OrderByDescending(row => row.Id).Take(request.Limit + 1).ToListAsync(cancellationToken);
    }

    public Task ReceiveAsync(IReadOnlyCollection<Guid> ids, DateTimeOffset now, CancellationToken cancellationToken) =>
        ReceiveAsync(context.Notifications.Where(row => ids.Contains(row.Id) && row.ReceivedAt == null), now, cancellationToken);

    public Task<bool> IsInListAsync(Person person, Guid id, CancellationToken cancellationToken) =>
        ListOf(person).AnyAsync(row => row.Id == id, cancellationToken);

    public async Task ReadUpToAsync(Person person, Guid upTo, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var unread = ListOf(person).Where(row => row.ReadAt == null && row.Id <= upTo);
        await ReceiveAsync(unread.Where(row => row.ReceivedAt == null), now, cancellationToken);
        await unread.ExecuteUpdateAsync(row => row.SetProperty(changed => changed.ReadAt, now), cancellationToken);
    }

    public Task<int> CountUnreadAsync(Person person, CancellationToken cancellationToken) =>
        ListOf(person).CountAsync(row => row.ReadAt == null, cancellationToken);

    public Task DeleteAllAsync(Person person, CancellationToken cancellationToken) => context.Notifications
        .Where(row => row.AccountId == person.AccountId && row.AccountKind == person.Kind).ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteBeforeAsync(bool isListed, DateTimeOffset moment, CancellationToken cancellationToken) =>
        context.Notifications.Where(row => row.IsListed == isListed && row.CreatedAt < moment).ExecuteDeleteAsync(cancellationToken);

    private IQueryable<Notification> ListOf(Person person) => context.Notifications.Where(
        row => row.AccountId == person.AccountId && row.AccountKind == person.Kind && row.IsListed);

    /// <summary>As <see cref="Notification.Receive"/> does it with one.</summary>
    private static Task<int> ReceiveAsync(IQueryable<Notification> rows, DateTimeOffset now, CancellationToken cancellationToken) =>
        rows.ExecuteUpdateAsync(
            row => row
                .SetProperty(changed => changed.ReceivedAt, now)
                .SetProperty(changed => changed.PushState, changed => changed.PushState == PushState.Waiting ? PushState.Received : changed.PushState)
                .SetProperty(changed => changed.DueAt, (DateTimeOffset?)null),
            cancellationToken);
}
