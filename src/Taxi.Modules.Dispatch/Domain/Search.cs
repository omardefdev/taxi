using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Domain;

/// <summary>How a search ended. The trip decides it (PLAN-18 section 3.9).</summary>
internal enum SearchEnd
{
    Accepted,
    NoDriverFound,
    Cancelled,
}

/// <summary>The seven settings of a search, as they were at its start.</summary>
internal sealed record SearchTerms(
    int InitialRadiusKm, int OfferSeconds, int BroadcastSize, int SearchSeconds, int RadiusWidenings, int RadiusFactor, int ManualSearchSeconds);

/// <summary>
/// One run of the dispatch for a trip: from the moment at which the trip enters <c>Searching</c> to an acceptance, a
/// cancellation or the end of its time (PLAN-18 section 3.1). A trip that a driver gave back gets a new one. It keeps no
/// place, and every wait of it is a moment here, so a restart of the server loses none.
/// </summary>
internal sealed class Search : IRowVersioned
{
    /// <summary>So long a search waits that can do nothing now, until it looks again.</summary>
    public static readonly TimeSpan Pause = TimeSpan.FromSeconds(5);

    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    /// <summary>
    /// The version of the trip in this search. An event of the trip with a greater one came after the start of this
    /// search, and the first of them ended it.
    /// </summary>
    public required long TripVersion { get; init; }

    /// <summary>The mode that the trip keeps from its request on.</summary>
    public required DispatchMode Mode { get; init; }

    /// <summary>When the trip entered this search.</summary>
    public required DateTimeOffset StartedAt { get; init; }

    public required int InitialRadiusKm { get; init; }

    public required int OfferSeconds { get; init; }

    public required int BroadcastSize { get; init; }

    public required int SearchSeconds { get; init; }

    public required int RadiusWidenings { get; init; }

    public required int RadiusFactor { get; init; }

    public required int ManualSearchSeconds { get; init; }

    /// <summary>How many times the radius has grown.</summary>
    public int Widenings { get; private set; }

    /// <summary>When a round has something to do for the search. An offer that a driver rejects brings it forward.</summary>
    public DateTimeOffset DueAt { get; private set; }

    /// <summary>Null while the search runs.</summary>
    public SearchEnd? Outcome { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    /// <inheritdoc />
    public long RowVersion { get; private set; }

    public bool IsRunning => EndedAt is null;

    /// <summary>The time of the search is over.</summary>
    public DateTimeOffset EndsAt => StartedAt.AddSeconds(Mode == DispatchMode.Manual ? ManualSearchSeconds : SearchSeconds);

    /// <summary>So many open offers the search sends by itself (C-02 BR-4). In the mode <c>Manual</c> it waits for staff.</summary>
    public int Slots => Mode switch
    {
        DispatchMode.Broadcast => BroadcastSize,
        DispatchMode.Sequential => 1,
        _ => 0,
    };

    public int RadiusMetres => SearchRadius.MetresAt(InitialRadiusKm, RadiusFactor, Widenings);

    public static Search Begin(TripSearch trip, SearchTerms terms, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        TripId = trip.TripId,
        TripVersion = trip.Version,
        Mode = trip.Mode,
        StartedAt = trip.Since,
        InitialRadiusKm = terms.InitialRadiusKm,
        OfferSeconds = terms.OfferSeconds,
        BroadcastSize = terms.BroadcastSize,
        SearchSeconds = terms.SearchSeconds,
        RadiusWidenings = terms.RadiusWidenings,
        RadiusFactor = terms.RadiusFactor,
        ManualSearchSeconds = terms.ManualSearchSeconds,
        DueAt = trip.Since,
    };

    /// <summary>The deadline of an offer that is sent now: it never comes after the end of the search.</summary>
    public DateTimeOffset DeadlineFrom(DateTimeOffset now) => Earlier(now.AddSeconds(OfferSeconds), EndsAt);

    /// <summary>Lets the radius grow by one step.</summary>
    /// <returns>False when it is as large as it gets.</returns>
    public bool Widen()
    {
        if (Widenings >= RadiusWidenings || SearchRadius.MetresAt(InitialRadiusKm, RadiusFactor, Widenings + 1) <= RadiusMetres)
        {
            return false;
        }

        Widenings++;
        return true;
    }

    public void WaitUntil(DateTimeOffset moment) => DueAt = moment;

    public void Finish(SearchEnd outcome, DateTimeOffset now) => (Outcome, EndedAt) = (outcome, now);

    public static DateTimeOffset Earlier(DateTimeOffset one, DateTimeOffset other) => one < other ? one : other;
}

/// <summary>How large the radius of a search is (PLAN-18 section 3.6).</summary>
internal static class SearchRadius
{
    /// <summary>It never grows beyond this, whatever the settings say.</summary>
    public const int LargestMetres = 50_000;

    /// <param name="initialKm">The radius at the start.</param>
    /// <param name="factor">What each step multiplies it by.</param>
    /// <param name="widenings">How many steps it has made.</param>
    public static int MetresAt(int initialKm, int factor, int widenings)
    {
        var metres = initialKm * 1000L;
        for (var step = 0; step < widenings && metres < LargestMetres; step++)
        {
            metres *= factor;
        }

        return (int)Math.Min(metres, LargestMetres);
    }
}
