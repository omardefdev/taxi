using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Identity;
using Taxi.Shared.Messaging;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Calls the round of this server right after a code was stored, without waiting for its next look.</summary>
internal sealed class CodeMessageSignal : IDisposable
{
    private readonly SemaphoreSlim _signal = new(0);

    public void Give()
    {
        lock (_signal)
        {
            // One is enough: a round finds every code that waits.
            if (_signal.CurrentCount == 0)
            {
                _signal.Release();
            }
        }
    }

    /// <summary>True after a signal, and false when the time is over.</summary>
    public Task<bool> WaitAsync(TimeSpan longest, CancellationToken cancellationToken) => _signal.WaitAsync(longest, cancellationToken);

    public void Dispose() => _signal.Dispose();
}

/// <summary>
/// The SMS of a code that a server has taken, with what its text needs. It is no record, because it holds a name.
/// </summary>
internal sealed class TakenCode
{
    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    public required Guid RiderId { get; init; }

    /// <summary>Whether it still opens the trip. The version before PLAN-20 ends no code.</summary>
    public required bool Counts { get; init; }

    public required string? Sealed { get; init; }

    public required string? DriverFirstName { get; init; }

    public required string? Plate { get; init; }
}

/// <summary>Keeps what became of the SMS of each code. Every step of it is one statement without a transaction around it.</summary>
internal interface ICodeMessageStore
{
    /// <summary>
    /// Takes the oldest code whose SMS waits, and notes <see cref="TripCodeSms.Sending"/>. Several servers may ask at one
    /// moment, and each code goes to one of them. Null when none waits.
    /// </summary>
    Task<TakenCode?> TakeNextAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Notes what became of an SMS that this server took.</summary>
    Task NoteAsync(Guid codeId, TripCodeSms result, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// Ends the codes of trips that take none, and removes the digits of the ones that have ended. The steps of a trip do
    /// that themselves, but the version before PLAN-20 does not, and a release can go back to it for a while.
    /// </summary>
    Task ClearAsync(DateTimeOffset now, CancellationToken cancellationToken);
}

/// <summary>
/// Sends the codes which wait (PLAN-20 section 3.4). Each code goes out once: it is noted before, and when a server stops in
/// the middle, nobody tries again. The rider has the code in the trip, and staff can read it out.
/// </summary>
internal sealed partial class CodeMessages(IServiceScopeFactory scopes, TimeProvider clock, ILogger<CodeMessages> logger)
{
    /// <summary>So many codes go out side by side in one server.</summary>
    public const int SideBySide = 10;

    /// <summary>The longest wait for one SMS, with the question for the number of the rider.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Sends everything that waits now.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var places = new List<Task>();
        await FillAsync(places, cancellationToken);
        await Task.WhenAll(places);
    }

    /// <summary>
    /// Gives what waits to the places that are free, and does not wait for their end. So a provider that keeps one message
    /// for long holds up no other one. Mostly nothing waits, and then this is one question to the database.
    /// </summary>
    /// <param name="places">The places of a server. One that has ended leaves the list, and its failure comes out here.</param>
    /// <param name="cancellationToken">Ends the places too.</param>
    public async Task FillAsync(List<Task> places, CancellationToken cancellationToken)
    {
        foreach (var ended in places.FindAll(place => place.IsCompleted))
        {
            places.Remove(ended);
            await ended;
        }

        while (places.Count < SideBySide && await TakeAsync(cancellationToken) is { } next)
        {
            places.Add(GoOnAsync(next, cancellationToken));
        }
    }

    /// <summary>One place: it goes on with the next code until none waits.</summary>
    private async Task GoOnAsync(TakenCode taken, CancellationToken cancellationToken)
    {
        for (var next = taken; next is not null; next = await TakeAsync(cancellationToken))
        {
            var result = await SendAsync(next, cancellationToken);
            await using var scope = scopes.CreateAsyncScope();
            // It has happened, also when the server stops now.
            await scope.ServiceProvider.GetRequiredService<ICodeMessageStore>()
                .NoteAsync(next.Id, result, clock.GetUtcNow(), CancellationToken.None);
        }
    }

    private async Task<TakenCode?> TakeAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICodeMessageStore>().TakeNextAsync(clock.GetUtcNow(), cancellationToken);
    }

    /// <summary>Nothing of the database is open while the other modules are asked.</summary>
    private async Task<TripCodeSms> SendAsync(TakenCode taken, CancellationToken cancellationToken)
    {
        using var inTime = new CancellationTokenSource(Patience, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(inTime.Token, cancellationToken);
        try
        {
            // A provider that does not listen to the end of its time holds back nobody.
            return await HandOverAsync(taken, ending.Token).WaitAsync(ending.Token);
        }
#pragma warning disable CA1031 // Whatever fails there, the rider has the code in the trip.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            // The kind alone: the text of a failure could repeat the number or the code.
            LogFailed(logger, SmsKinds.TripCode, TripCodeSms.Failed, failure.GetType().Name);
            return TripCodeSms.Failed;
        }
    }

    private async Task<TripCodeSms> HandOverAsync(TakenCode taken, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        if (!taken.Counts || taken.Sealed is not { } kept || services.GetRequiredService<ICodeSeal>().Open(taken.TripId, kept) is not { } digits
            || await services.GetRequiredService<IAccountContacts>().FindAsync(AccountKind.Rider, taken.RiderId, cancellationToken) is not { } rider)
        {
            return TripCodeSms.Impossible;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["code"] = digits };
        if (taken.DriverFirstName is { } name)
        {
            values["driverName"] = name;
        }

        if (taken.Plate is { } plate)
        {
            values["plate"] = plate;
        }

        var isTaken = await services.GetRequiredService<ISmsSender>()
            .SendAsync(new(SmsKinds.TripCode, rider.Phone, rider.Language, values), cancellationToken);
        return isTaken ? TripCodeSms.Taken : TripCodeSms.Impossible;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "An SMS {Kind} ended as {State} ({Failure}). Nobody tries again")]
    private static partial void LogFailed(ILogger logger, string kind, TripCodeSms state, string failure);
}
