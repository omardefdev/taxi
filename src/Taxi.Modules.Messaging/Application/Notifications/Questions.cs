using Microsoft.Extensions.Logging;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>What another module answered. An answer without a value means that nobody knows it.</summary>
internal readonly struct Reply<T>
    where T : class
{
    private Reply(T? value, bool hasFailed) => (Value, HasFailed) = (value, hasFailed);

    public T? Value { get; }

    /// <summary>Whether the question failed. A later one can have an answer.</summary>
    public bool HasFailed { get; }

    public static Reply<T> Of(T? value) => new(value, hasFailed: false);

    public static Reply<T> Failure { get; } = new(null, hasFailed: true);
}

/// <summary>
/// Asks another module for something that a notification would like to know. A handler that fails holds back every later
/// event of its trip, for every module. So a question that fails, or takes too long, is one without an answer
/// (PLAN-19 section 3.2).
/// </summary>
internal sealed partial class Questions(TimeProvider clock, ILogger<Questions> logger)
{
    /// <summary>The longest wait for one answer.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    /// <param name="what">What the log calls the question.</param>
    /// <param name="question">Asks it.</param>
    /// <param name="cancellationToken">Ends the wait because the caller is gone. That is no failure.</param>
    public async Task<Reply<T>> AskAsync<T>(string what, Func<CancellationToken, Task<T?>> question, CancellationToken cancellationToken)
        where T : class
    {
        using var inTime = new CancellationTokenSource(Patience, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(inTime.Token, cancellationToken);
        try
        {
            return Reply<T>.Of(await question(ending.Token));
        }
#pragma warning disable CA1031 // Whatever fails there, the notification goes on without it.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            // The kind alone: the text of a failure could repeat what somebody asked with.
            LogFailed(logger, what, failure.GetType().Name);
            return Reply<T>.Failure;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A notification goes on without {What}, because the question failed ({Failure})")]
    private static partial void LogFailed(ILogger logger, string what, string failure);
}
