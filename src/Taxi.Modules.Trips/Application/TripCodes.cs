using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Taxi.Modules.Trips.Domain;

namespace Taxi.Modules.Trips.Application;

/// <summary>Makes, compares and ends the codes of the trips.</summary>
internal sealed class TripCodes(ITripCodeStore store, ICodeSeal seal, ICodeDigits digits) : ITripCodes
{
    /// <summary>
    /// So many draws may meet a taken code. With half of all codes taken it happens once in 10^15 times. After them the
    /// next free code above the last draw is the one, so that a choice always ends.
    /// </summary>
    private const int MostDraws = 50;

    public Task PrepareAsync(CancellationToken cancellationToken) => store.ReadTakenAsync(cancellationToken);

    public async Task<CodeVerdict> CompareAsync(Trip trip, string typed, CancellationToken cancellationToken)
    {
        if (await FindAsync(trip, cancellationToken) is not { AttemptsLeft: > 0, Digits: { } right } code)
        {
            return new(CodeResult.Locked, 0);
        }

        if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(typed), Encoding.ASCII.GetBytes(right)))
        {
            return new(CodeResult.Right, code.AttemptsLeft);
        }

        var left = code.AttemptsLeft - 1;
        await store.SetAttemptsAsync(code.Row.Id, left, cancellationToken);
        return new(CodeResult.Wrong, left);
    }

    public async Task<OpenCode> MakeAsync(Trip trip, DateTimeOffset now, Guid? issuedBy, CancellationToken cancellationToken)
    {
        await store.EndAsync(trip.Id, now, cancellationToken);
        var chosen = await ChooseAsync(trip, await store.TakeTurnAsync(cancellationToken), cancellationToken);
        var code = TripCode.Make(trip, seal.Seal(trip.Id, chosen), now, issuedBy);
        await store.AddAsync(code, cancellationToken);
        return new() { Row = code, Digits = chosen };
    }

    public Task EndAsync(Trip trip, DateTimeOffset now, CancellationToken cancellationToken) => trip.State.IsEnded()
        ? store.ClearAsync(trip.Id, now, cancellationToken)
        : store.EndAsync(trip.Id, now, cancellationToken);

    public async Task<OpenCode?> FindAsync(Trip trip, CancellationToken cancellationToken) =>
        trip is { AcceptedAt: { } since } && trip.State.TakesCode() && await store.FindAsync(trip.Id, since, cancellationToken) is { } code
            ? new() { Row = code, Digits = code.Sealed is { } kept ? seal.Open(trip.Id, kept) : null }
            : null;

    private async Task<string> ChooseAsync(Trip trip, IReadOnlySet<string> taken, CancellationToken cancellationToken)
    {
        var length = trip.CodeLength;
        var drawn = digits.Draw(length);
        for (var draw = 1; draw < MostDraws && taken.Contains(drawn); draw++)
        {
            drawn = digits.Draw(length);
        }

        // More open trips than codes. A driver compares only with the code of his own trip, so two trips may share one then.
        // An earlier code of this trip stays forbidden.
        return !taken.Contains(drawn) ? drawn
            : NextFree(drawn, taken) ?? NextFree(drawn, await store.ListOwnAsync(trip.Id, cancellationToken))
            ?? throw new InvalidOperationException("A trip had every code of its length.");
    }

    /// <summary>The first code above this one that is free, with 0000 after 9999. Null when none is.</summary>
    private static string? NextFree(string from, IReadOnlySet<string> taken)
    {
        var count = (int)Math.Pow(10, from.Length);
        var start = int.Parse(from, NumberStyles.None, CultureInfo.InvariantCulture);
        return Enumerable.Range(1, count)
            .Select(step => ((start + step) % count).ToString(CultureInfo.InvariantCulture).PadLeft(from.Length, '0'))
            .FirstOrDefault(code => !taken.Contains(code));
    }
}
