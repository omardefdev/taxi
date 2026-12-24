using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>A place of the table with its names in the form in which they are compared.</summary>
internal sealed class KnownPlace(Place place)
{
    private readonly SearchedText[] _names =
        [.. new[] { place.NameArabic, place.NameEnglish }.OfType<string>().Select(name => new SearchedText(name))];

    public Guid Id { get; } = place.Id;

    public GeoPoint Point { get; } = place.Point;

    /// <summary>The name for a reader. A place without an English name shows its Arabic one.</summary>
    public string NameIn(Language language) =>
        language == Language.English ? place.NameEnglish ?? place.NameArabic : place.NameArabic;

    /// <summary>The best rank of its names, or null when neither matches.</summary>
    public PlaceRank? RankFor(SearchedText text) => _names.Select(name => PlaceMatch.RankOf(text, name)).Min();

    /// <summary>Whether one of its names is this one.</summary>
    public bool HasName(SearchedText name) => RankFor(name) == PlaceRank.Same;
}
