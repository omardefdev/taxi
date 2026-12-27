namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>
/// Carries the messages from the server that sends one to the connections of every server. While it cannot, no
/// connection is open: an app that heard nothing would take silence for no news (PLAN-17 section 3.14).
/// </summary>
internal interface IChannelCarrier
{
    /// <summary>Raised when it can carry nothing any more.</summary>
    event Action? Lost;

    /// <summary>Nothing while it can carry nothing. After each loss it is another number.</summary>
    int? Turn { get; }

    /// <summary>Sends a message. Returns false when it was not carried, and then nobody has to look for a fault.</summary>
    Task<bool> CarryAsync(Func<Task> send);
}

/// <summary>For a server that stands alone. Its messages do not leave it.</summary>
internal sealed class MemoryCarrier : IChannelCarrier
{
    /// <inheritdoc />
    public event Action? Lost
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public int? Turn => 0;

    /// <inheritdoc />
    public async Task<bool> CarryAsync(Func<Task> send)
    {
        await send();
        return true;
    }
}
