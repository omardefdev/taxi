namespace Taxi.Persistence.Events;

/// <summary>The numbers of the dispatcher. docs/DECISIONS.md gives the reasons.</summary>
public sealed class EventOptions
{
    /// <summary>How often a module is asked for events when no signal comes, for example after a failure or from another instance.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How many events of one module an instance handles at the same time.</summary>
    public int Workers { get; set; } = 4;

    /// <summary>After so many failures an event is parked. With the pauses this is about 27 minutes.</summary>
    public int MaxAttempts { get; set; } = 12;

    /// <summary>The pause after the first failure. Each further one is twice as long.</summary>
    public TimeSpan FirstPause { get; set; } = TimeSpan.FromSeconds(1);

    public TimeSpan LongestPause { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>The pause of an event whose handler could not work, for example while the channel carries nothing.</summary>
    public TimeSpan PauseOfLater { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>A handler that needs longer has failed.</summary>
    public TimeSpan HandlerTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>The pause of a worker when the database does not answer.</summary>
    public TimeSpan DatabasePause { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>How long a handled event stays. A parked one stays until a person decides.</summary>
    public TimeSpan KeepHandled { get; set; } = TimeSpan.FromDays(7);

    /// <summary>How long the inbox remembers an event. Longer than the outbox, so that a parked event can be released.</summary>
    public TimeSpan KeepInbox { get; set; } = TimeSpan.FromDays(30);

    /// <summary>How often old rows are removed.</summary>
    public TimeSpan CleaningInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The pause after a number of failures: 1, 2, 4, 8 … seconds, up to ten minutes.</summary>
    public TimeSpan PauseAfter(int failures)
    {
        var pause = FirstPause * Math.Pow(2, Math.Min(failures - 1, 30));
        return pause < LongestPause ? pause : LongestPause;
    }
}
