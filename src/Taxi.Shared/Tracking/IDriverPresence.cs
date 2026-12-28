namespace Taxi.Shared.Tracking;

/// <summary>
/// Says when drivers sent their newest point that counts, and whether they are present. It tells no place. The answer
/// is the same while the fast store is away.
/// </summary>
public interface IDriverPresence
{
    /// <summary>
    /// The presence of each of these drivers now. A driver who never sent a point that counts is not in the answer. A
    /// driver is present while the moment of that point is not older than <c>cfg.tracking.presence_ttl_s</c>.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, DriverPresence>> FindAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);
}

/// <summary>What the server knows of the presence of a driver.</summary>
/// <param name="NewestAt">The moment that counts of his newest point.</param>
/// <param name="IsPresent">Whether that moment is recent enough.</param>
public sealed record DriverPresence(DateTimeOffset NewestAt, bool IsPresent);
