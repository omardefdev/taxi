using System.Text.Json.Serialization;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog.Application.Search;

// The answers are no records: a record would write the places into every log line that names it.

/// <summary>The places for a text.</summary>
internal sealed class PlacesFound
{
    /// <summary>The places of the company come first, and the places of the map after them.</summary>
    public required IReadOnlyList<PlaceFound> Items { get; init; }

    /// <summary>False when the search on the map did not answer. Then only places of the company are there.</summary>
    public required bool Complete { get; init; }
}

/// <summary>One place for a text.</summary>
internal sealed class PlaceFound
{
    public required string Name { get; init; }

    /// <summary>Where it is, for example its street, its quarter and its town. Left out when nobody knows.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    public required GeoPoint Place { get; init; }
}

/// <summary>The name of a point.</summary>
internal sealed class AddressFound
{
    /// <summary>What is at the point or near it. Left out when nothing known is near.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; init; }

    /// <summary>Where that is. Left out when nobody knows.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>False when the search on the map did not answer. The point may have a name then.</summary>
    public required bool Complete { get; init; }
}

/// <summary>
/// Looks for places in the places table and on the map (F-03, PLAN-11 section 3.10). The text and the
/// points stay in the request: they are stored nowhere and stand in no log.
/// </summary>
internal sealed class PlaceSearch(IPlaceMemory memory, IMapSearch map, ISettings settings)
{
    /// <summary>The longest text that somebody may send.</summary>
    public const int LongestText = 100;

    /// <summary>Within this distance a place of the table names a point.</summary>
    public const int NameMetres = 50;

    /// <summary>The places for a text, at most as many as the setting says.</summary>
    /// <param name="text">What a person typed.</param>
    /// <param name="near">The position of the request, when it has one.</param>
    /// <param name="language">The language of the names.</param>
    /// <param name="cancellationToken">Ends the waiting.</param>
    public async Task<PlacesFound> FindAsync(
        string text, GeoPoint? near, Language language, CancellationToken cancellationToken)
    {
        if (text.Length > LongestText)
        {
            throw Validation.Failure("q", FieldError.OutOfRange(0, LongestText));
        }

        var searched = new SearchedText(text);
        if (PlaceText.LettersIn(searched.Form) < await settings.GetAsync(CatalogSettings.SearchMinChars, cancellationToken))
        {
            return new() { Items = [], Complete = true };
        }

        var most = await settings.GetAsync(CatalogSettings.SearchResults, cancellationToken);
        var own = await FindOwnAsync(searched, near, most, language, cancellationToken);
        if (own.Count == most)
        {
            // There is no room for a place of the map.
            return new() { Items = [.. own.Select(place => ItemOf(place, language))], Complete = true };
        }

        var ofMap = await map.SearchAsync(text, near, most, language, cancellationToken);
        return new()
        {
            Items =
            [.. own.Select(place => ItemOf(place, language))
                .Concat((ofMap ?? []).Where(place => !own.Any(known => IsSame(known, place)))
                    .Select(place => new PlaceFound { Name = place.Name, Description = place.Description, Place = place.Point }))
                .Take(most)],
            Complete = ofMap is not null,
        };
    }

    /// <summary>The name of a point: the nearest place of the table, and else the nearest one of the map.</summary>
    public async Task<AddressFound> NameAsync(GeoPoint point, Language language, CancellationToken cancellationToken)
    {
        var own = (await memory.GetAsync(cancellationToken))
            .Select(place => (Place: place, Metres: place.Point.MetresTo(point)))
            .Where(near => near.Metres <= NameMetres)
            .OrderBy(near => near.Metres).ThenBy(near => near.Place.Id)
            .Select(near => near.Place).FirstOrDefault();
        if (own is not null)
        {
            return new() { Name = own.NameIn(language), Complete = true };
        }

        var ofMap = await map.FindNearestAsync(point, language, cancellationToken);
        return ofMap is [var nearest, ..]
            ? new() { Name = nearest.Name, Description = nearest.Description, Complete = true }
            : new() { Complete = ofMap is not null };
    }

    /// <summary>By the rank, then by the distance when there is a position, and then by the name.</summary>
    private async Task<IReadOnlyList<KnownPlace>> FindOwnAsync(
        SearchedText text, GeoPoint? near, int most, Language language, CancellationToken cancellationToken) =>
        [.. (await memory.GetAsync(cancellationToken))
            .Select(place => (Place: place, Rank: place.RankFor(text)))
            .Where(match => match.Rank is not null)
            .OrderBy(match => match.Rank)
            .ThenBy(match => near is null ? 0 : match.Place.Point.MetresTo(near))
            .ThenBy(match => match.Place.NameIn(language), StringComparer.Ordinal)
            .ThenBy(match => match.Place.Id)
            .Take(most).Select(match => match.Place)];

    private static PlaceFound ItemOf(KnownPlace place, Language language) => new() { Name = place.NameIn(language), Place = place.Point };

    /// <summary>The map often has a place of the company too. It must not stand there twice.</summary>
    private static bool IsSame(KnownPlace own, MapPlace ofMap) =>
        own.Point.MetresTo(ofMap.Point) <= IPlaces.SamePlaceMetres && own.HasName(new(ofMap.Name));
}
