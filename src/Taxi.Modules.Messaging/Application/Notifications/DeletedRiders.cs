using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>
/// A rider deleted the account, so the list goes (F-12 BR-8). One whose push is on its way loses its row as well: the round
/// leaves a row alone that is gone. An account that nobody knows here has no rows, and that is no failure.
/// </summary>
internal sealed class DeletedRiders(INotificationStore store) : IHandles<RiderDeleted>
{
    public Task HandleAsync(EventEnvelope<RiderDeleted> envelope, CancellationToken cancellationToken) =>
        store.DeleteAllAsync(new(AccountKind.Rider, envelope.Data.RiderId), cancellationToken);
}
