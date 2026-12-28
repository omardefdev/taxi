namespace Taxi.Modules.Messaging.Application.Pushes;

/// <summary>The pushes that the test provider keeps in place of sending them.</summary>
internal interface ISentPushes
{
    /// <summary>The newest first.</summary>
    IReadOnlyList<SentPush> Newest { get; }
}

/// <summary>A push, and when the test provider got it. Nothing here says which phone it was for.</summary>
internal sealed class SentPush(DateTimeOffset at, PushMessage message)
{
    public DateTimeOffset At { get; } = at;

    public PushMessage Message { get; } = message;
}
