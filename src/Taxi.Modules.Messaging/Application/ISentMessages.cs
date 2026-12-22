namespace Taxi.Modules.Messaging.Application;

/// <summary>The messages that the test provider keeps instead of sending them.</summary>
internal interface ISentMessages
{
    /// <summary>The newest first.</summary>
    IReadOnlyList<SentSms> Newest { get; }
}

/// <summary>A message, and when the test provider got it.</summary>
internal sealed class SentSms(DateTimeOffset at, ReadySms message)
{
    public DateTimeOffset At { get; } = at;

    public ReadySms Message { get; } = message;
}
