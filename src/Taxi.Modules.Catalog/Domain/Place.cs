using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>An entry of the company's own places table.</summary>
internal sealed class Place : IRowVersioned
{
    public Guid Id { get; init; }

    public required string NameArabic { get; set; }

    /// <summary>Null when the place has no English name. A reader then gets the Arabic one.</summary>
    public string? NameEnglish { get; set; }

    public required GeoPoint Point { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }

    public long RowVersion { get; private set; }
}
