using System.Globalization;
using System.Text.Json.Serialization;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>Asks the search service, Photon, for places and for the name of a point.</summary>
internal sealed class SearchService(MapServices services) : IMapSearch
{
    /// <summary>
    /// The places that a taxi can drive to: a house or a named place, a street, a quarter, a town, a
    /// village. No governorate, no district of the administration, no mountain and no river.
    /// </summary>
    internal static readonly string[] Layers = ["house", "street", "locality", "district", "city", "other"];

    internal static readonly string[] Excluded =
        ["osm.place.state", "osm.place.district", "osm.place.subdistrict", "osm.natural", "osm.waterway"];

    /// <summary>How far the position of the request reaches, as the zoom of a map: about a city.</summary>
    internal const int Zoom = 12;

    /// <summary>How much the importance of a place counts against its distance, from 0 to 1.</summary>
    internal const double BiasScale = 0.4;

    /// <summary>The distance in which a place of the map names a point, in kilometres.</summary>
    private const string NameKilometres = "0.1";

    /// <summary>
    /// What a server asks for practice. The texts differ in their kind, their length, their language and
    /// their spelling, because the search service loads the code for each of them when it first needs it.
    /// </summary>
    private static readonly (string Text, GeoPoint? Near, Language Language)[] Practice =
    [
        .. from question in new (string Text, Language Language)[]
            {
                ("ساحة الأمويين", Language.Arabic), ("مشفى", Language.Arabic), ("شارع بغداد", Language.Arabic),
                ("جامعة حلب", Language.Arabic), ("الازقيه", Language.Arabic), ("صيدلية الشفاء", Language.Arabic),
                ("حمص", Language.Arabic), ("مطار دمشق الدولي", Language.Arabic),
                ("Umayyad Square", Language.English), ("hospital", Language.English), ("Alep", Language.English),
                ("Baghdad Street", Language.English),
            }
            from near in new GeoPoint?[] { null, new(33.5138, 36.2765) }
            select (question.Text, near, question.Language),
    ];

    private static readonly string Kinds = string.Concat(
        Layers.Select(layer => "&layer=" + layer).Concat(Excluded.Select(kind => "&exclude=" + kind)));

    public Task<IReadOnlyList<MapPlace>?> SearchAsync(
        string text, GeoPoint? near, int most, Language language, CancellationToken cancellationToken) =>
        AskAsync(QuestionFor(text, near, most, language), language, cancellationToken);

    /// <summary>
    /// Asks every question of the practice, as people do, and nobody gets the answers. It ends at the
    /// first answer that was not there in time.
    /// </summary>
    /// <returns>Whether every answer was there in time.</returns>
    public async Task<bool> PractiseAsync(CancellationToken cancellationToken)
    {
        foreach (var (text, near, language) in Practice)
        {
            if (!await services.Search.PractiseAsync<PlacesBody, IReadOnlyList<MapPlace>>(
                QuestionFor(text, near, 10, language), body => Read(body, language), cancellationToken))
            {
                return false;
            }
        }

        return true;
    }

    private static string QuestionFor(string text, GeoPoint? near, int most, Language language)
    {
        var question = $"/api?q={Uri.EscapeDataString(PlaceText.ForMap(text))}&lang={Languages.CodeOf(language)}"
            + $"&limit={most.ToString(CultureInfo.InvariantCulture)}{Kinds}";
        if (near is not null)
        {
            question += $"&{Position(near)}&zoom={Zoom.ToString(CultureInfo.InvariantCulture)}"
                + $"&location_bias_scale={BiasScale.ToString(CultureInfo.InvariantCulture)}";
        }

        return question;
    }

    public Task<IReadOnlyList<MapPlace>?> FindNearestAsync(GeoPoint point, Language language, CancellationToken cancellationToken) =>
        AskAsync(
            $"/reverse?{Position(point)}&lang={Languages.CodeOf(language)}&radius={NameKilometres}&limit=1{Kinds}",
            language,
            cancellationToken);

    private static string Position(GeoPoint place) => $"lat={MapNumbers.Text(place.Lat)}&lon={MapNumbers.Text(place.Lng)}";

    private Task<IReadOnlyList<MapPlace>?> AskAsync(string question, Language language, CancellationToken cancellationToken) =>
        services.Search.AskAsync<PlacesBody, IReadOnlyList<MapPlace>>(question, body => Read(body, language), cancellationToken);

    /// <summary>Null when a place has no point on the earth. A place without any name is left out.</summary>
    private static List<MapPlace>? Read(PlacesBody body, Language language)
    {
        var places = new List<MapPlace>();
        foreach (var feature in body.Features)
        {
            if (feature.Geometry.Coordinates is not [var lng, var lat, ..] || !GeoPoint.IsLatitude(lat) || !GeoPoint.IsLongitude(lng))
            {
                return null;
            }

            if (Describe(feature.Properties, language) is var (name, description))
            {
                places.Add(new() { Name = name, Description = description, Point = new(lat, lng) });
            }
        }

        return places;
    }

    /// <summary>
    /// The name is the one of the data, or the street with the number for a house without one. The
    /// description goes from the small to the large, and says nothing twice.
    /// </summary>
    private static (string Name, string? Description)? Describe(PropertiesBody place, Language language)
    {
        var (name, street) = (PlaceName.Clean(place.Name), PlaceName.Clean(place.Street));
        // A number without its street says nothing.
        var address = street.Length > 0 ? PlaceName.Clean($"{street} {place.HouseNumber}") : "";
        if (name.Length == 0 && address.Length == 0)
        {
            return null;
        }

        var parts = new[] { name, address, PlaceName.Clean(place.District ?? place.Locality), PlaceName.Clean(place.City), PlaceName.Clean(place.State) }
            .Where(part => part.Length > 0)
            .DistinctBy(PlaceText.FormOf, StringComparer.Ordinal)
            .ToList();
        var separator = language == Language.Arabic ? "، " : ", ";
        return (parts[0], parts.Count > 1 ? string.Join(separator, parts.Skip(1)) : null);
    }

    // What the service answers, as far as somebody reads it here: GeoJSON.

    private sealed class PlacesBody
    {
        public required IReadOnlyList<FeatureBody> Features { get; init; }
    }

    private sealed class FeatureBody
    {
        public required GeometryBody Geometry { get; init; }

        public required PropertiesBody Properties { get; init; }
    }

    private sealed class GeometryBody
    {
        /// <summary>The longitude first.</summary>
        public required IReadOnlyList<double> Coordinates { get; init; }
    }

    private sealed class PropertiesBody
    {
        public string? Name { get; init; }

        public string? Street { get; init; }

        [JsonPropertyName("housenumber")]
        public string? HouseNumber { get; init; }

        public string? Locality { get; init; }

        public string? District { get; init; }

        public string? City { get; init; }

        /// <summary>The governorate. Without it two villages of one name look the same.</summary>
        public string? State { get; init; }
    }
}
