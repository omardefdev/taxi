using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Application.Places;

/// <summary>Where the places are kept.</summary>
internal interface IPlaceStore
{
    /// <summary>All places, only to read.</summary>
    Task<IReadOnlyList<Place>> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs one change while no other change of the table runs, so that a rule about all places holds. What
    /// the step did is saved together with the entries of the audit log. When the step throws, nothing is saved.
    /// </summary>
    Task<T> ChangeAsync<T>(Func<PlaceTable, T> step, CancellationToken cancellationToken);
}

/// <summary>The table during a change.</summary>
/// <param name="rows">What is there now. A step may change a row.</param>
internal sealed class PlaceTable(IReadOnlyList<Place> rows)
{
    public IReadOnlyList<Place> Rows { get; } = rows;

    /// <summary>What the step adds.</summary>
    public List<Place> Added { get; } = [];

    /// <summary>What the step removes.</summary>
    public List<Place> Removed { get; } = [];
}
