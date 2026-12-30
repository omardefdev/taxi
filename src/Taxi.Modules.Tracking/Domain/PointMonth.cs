using System.Globalization;

namespace Taxi.Modules.Tracking.Domain;

/// <summary>A month by the calendar of UTC. The points of its measured times stand in a partition of their own.</summary>
/// <param name="First">Its first day.</param>
internal readonly record struct PointMonth(DateOnly First)
{
    /// <summary>The partition of every point whose month has none.</summary>
    public const string Elsewhere = "location_pings_elsewhere";

    private const string Name = "location_pings_";

    private const string Form = "yyyy_MM";

    /// <summary>Its first moment.</summary>
    public DateTimeOffset Begin => new(First, default, TimeSpan.Zero);

    /// <summary>The first moment after it.</summary>
    public DateTimeOffset End => Next(1).Begin;

    /// <summary>The name of its partition, which the function <c>tracking.add_location_month</c> gives it.</summary>
    public string Partition => string.Create(CultureInfo.InvariantCulture, $"{Name}{First.ToString(Form, CultureInfo.InvariantCulture)}");

    public static PointMonth Of(DateTimeOffset moment) => new(new DateOnly(moment.UtcDateTime.Year, moment.UtcDateTime.Month, 1));

    /// <summary>The month whose partition has this name.</summary>
    public static PointMonth OfPartition(string partition) => new(DateOnly.ParseExact(partition[Name.Length..], Form, CultureInfo.InvariantCulture));

    /// <summary>The month that comes so many months later.</summary>
    public PointMonth Next(int months) => new(First.AddMonths(months));
}
