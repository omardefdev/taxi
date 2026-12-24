using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Catalog.Application.Search;

/// <summary>The search in the data of the map. Null means everywhere that the service did not answer.</summary>
internal interface IMapSearch
{
    /// <summary>The places for a text, the best one first.</summary>
    /// <param name="text">What a person typed.</param>
    /// <param name="near">Places near it come sooner. Null when the position is not known.</param>
    /// <param name="most">The most places of the answer.</param>
    /// <param name="language">The language of the names, where the data have it.</param>
    /// <param name="cancellationToken">Ends the waiting.</param>
    Task<IReadOnlyList<MapPlace>?> SearchAsync(
        string text, GeoPoint? near, int most, Language language, CancellationToken cancellationToken);

    /// <summary>The nearest place within 100 metres of a point, or an empty list.</summary>
    Task<IReadOnlyList<MapPlace>?> FindNearestAsync(GeoPoint point, Language language, CancellationToken cancellationToken);
}

/// <summary>A place of the map.</summary>
internal sealed class MapPlace
{
    public required string Name { get; init; }

    /// <summary>The street, the quarter, the town and the governorate, as far as the data have them.</summary>
    public string? Description { get; init; }

    public required GeoPoint Point { get; init; }
}
