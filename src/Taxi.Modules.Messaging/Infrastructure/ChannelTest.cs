using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>Sends the event of a test on the way of every other message: with a save, through the outbox.</summary>
internal sealed class ChannelTest(MessagingDbContext context, IRealtimeSender sender, TimeProvider clock) : IChannelTest
{
    /// <inheritdoc />
    public Task SendAsync(RealtimeReceiver receiver, string note, CancellationToken cancellationToken)
    {
        var test = Guid.CreateVersion7(clock.GetUtcNow());
        sender.SendWithChange(receiver, RealtimeSubject.Record("channel test", test, sequence: 1), new ChannelTested(note));
        return context.SaveChangesAsync(cancellationToken);
    }
}
