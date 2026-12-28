using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Tracking.Application;

/// <summary>
/// The newest accepted point of each driver, in the fast store. It is a faster way to what the table says: every
/// answer is null while the store is away, and a driver can be missing from it.
/// </summary>
internal interface INewestPoints
{
    /// <summary>A place stays here for so long after its moment.</summary>
    static readonly TimeSpan Kept = TimeSpan.FromHours(12);

    /// <summary>
    /// Makes a point the newest one of its driver when its moment is later than that of the point that is there. Of two
    /// points with one moment the one that was measured later stays.
    /// </summary>
    /// <returns>Whether it is the newest one now, or null when the store is away.</returns>
    Task<bool?> PutAsync(Guid driverId, NewestPoint point);

    /// <summary>The points of these drivers, without the ones who have none here.</summary>
    Task<IReadOnlyDictionary<Guid, NewestPoint>?> FindAsync(IReadOnlyCollection<Guid> drivers);

    /// <summary>Every driver whose point has its moment at the given time or later.</summary>
    Task<IReadOnlyDictionary<Guid, NewestPoint>?> ListAsync(DateTimeOffset since);

    /// <summary>
    /// The nearest drivers around a point whose moment is at the given time or later. The distance is counted a little
    /// generously, so whoever asks measures it again. It is null too when the store came after the given time: a driver
    /// who sent his place before that can be missing.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, NewestPoint>?> FindNearAsync(GeoPoint point, int withinMetres, int most, DateTimeOffset since);
}
