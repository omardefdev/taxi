using Taxi.Modules.Trips.Domain;

namespace Taxi.Modules.Trips.Application;

/// <summary>What a typed code is.</summary>
internal enum CodeResult
{
    /// <summary>It is the code of the trip.</summary>
    Right,

    /// <summary>It is not. The attempt counts.</summary>
    Wrong,

    /// <summary>No code of this trip opens anything until staff issue a new one.</summary>
    Locked,
}

/// <summary>What became of a typed code. It holds no digit.</summary>
/// <param name="Result">What the code is.</param>
/// <param name="AttemptsLeft">How many wrong codes the driver may still type.</param>
internal sealed record CodeVerdict(CodeResult Result, int AttemptsLeft);

/// <summary>A code that counts, opened for somebody who may read it. It is no record, because it holds the digits.</summary>
internal sealed class OpenCode
{
    public required TripCode Row { get; init; }

    /// <summary>Null when no key opens it. The code counts as locked then.</summary>
    public required string? Digits { get; init; }

    public int AttemptsLeft => Digits is null ? 0 : Row.AttemptsLeft;
}

/// <summary>
/// The codes of the trips (C-05, PLAN-20 sections 3.1 and 3.2). Whoever changes one holds the row of its trip: see
/// <see cref="TripSteps"/> for the order of the locks. A code goes into no log and into no text of an error.
/// </summary>
internal interface ITripCodes
{
    /// <summary>
    /// Reads the codes that are taken, before the transaction of an acceptance. Nothing depends on it: whoever did not
    /// call it reads all of them while the others wait.
    /// </summary>
    Task PrepareAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Compares what the driver typed with the code of the trip, whose row the caller holds. A wrong one takes an
    /// attempt. It is stored with the transaction, so the caller must not go back after a refusal.
    /// </summary>
    Task<CodeVerdict> CompareAsync(Trip trip, string digits, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a code for a trip whose row the caller has changed already, and ends the one before. It waits for its turn,
    /// so it is the last thing of a step.
    /// </summary>
    Task<OpenCode> MakeAsync(Trip trip, DateTimeOffset now, Guid? issuedBy, CancellationToken cancellationToken);

    /// <summary>Ends the code of a trip whose row the caller has changed already.</summary>
    /// <param name="trip">The trip. When it has ended, the encrypted digits of all its codes go too.</param>
    /// <param name="now">The moment.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    Task EndAsync(Trip trip, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The code that counts for a trip in <c>Accepted</c> or <c>Arrived</c>, or null when it has none.</summary>
    Task<OpenCode?> FindAsync(Trip trip, CancellationToken cancellationToken);
}

/// <summary>Where the digits of a code come from. A test chooses them.</summary>
internal interface ICodeDigits
{
    /// <summary>So many digits, each as likely as the others. The first one can be a zero.</summary>
    string Draw(int length);
}

/// <summary>Encrypts the digits of a code for one trip, so that no table shows them.</summary>
internal interface ICodeSeal
{
    string Seal(Guid tripId, string digits);

    /// <summary>The digits, or null when no key of this server opens them, or when they belong to another trip.</summary>
    string? Open(Guid tripId, string sealedDigits);
}

/// <summary>Keeps the codes. Each change is stored at once, in the transaction that is open.</summary>
internal interface ITripCodeStore
{
    /// <summary>
    /// The code of a trip that has not ended and was not made before a moment, or null. The version before PLAN-20 ends no
    /// code, so one from before the acceptance can be left.
    /// </summary>
    Task<TripCode?> FindAsync(Guid tripId, DateTimeOffset since, CancellationToken cancellationToken);

    Task AddAsync(TripCode code, CancellationToken cancellationToken);

    Task SetAttemptsAsync(Guid codeId, int left, CancellationToken cancellationToken);

    /// <summary>Ends every code of a trip that has no end. An SMS that waits does not go out any more.</summary>
    Task EndAsync(Guid tripId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Ends every code of a trip that has ended itself, and removes the encrypted digits of all of them.</summary>
    Task ClearAsync(Guid tripId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The digits that open trips have or had, as far as this scope has read them.</summary>
    Task<IReadOnlySet<string>> ReadTakenAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Waits until no other transaction chooses a code, and reads the digits that came since the last look of this scope.
    /// The turn ends with the transaction.
    /// </summary>
    Task<IReadOnlySet<string>> TakeTurnAsync(CancellationToken cancellationToken);

    /// <summary>The codes that a trip had, opened. One that no key opens is not in the answer.</summary>
    Task<IReadOnlySet<string>> ListOwnAsync(Guid tripId, CancellationToken cancellationToken);
}
