namespace Taxi.Shared.Audit;

/// <summary>
/// The body of the event that carries an audit record from the module that changes something to the
/// log. No other code reads it. It is no record, because its values can be names and phone numbers.
/// </summary>
public sealed class AuditRecorded
{
    /// <summary>The staff account, or null for the system.</summary>
    public Guid? ActorId { get; init; }

    public string? ActorName { get; init; }

    public required string Action { get; init; }

    public required string SubjectKind { get; init; }

    public required string SubjectId { get; init; }

    public required IReadOnlyList<AuditChange> Changes { get; init; }

    public string? NetworkAddress { get; init; }

    public string? TraceId { get; init; }
}

/// <summary>Writes the audit records of all modules into the log. The module Support implements it.</summary>
public interface IAuditReceiver
{
    /// <summary>Called once for each record. The caller saves.</summary>
    /// <param name="id">The identifier of the event, which the entry keeps.</param>
    /// <param name="occurredAt">When the change was made.</param>
    /// <param name="recorded">The record.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    Task ReceiveAsync(Guid id, DateTimeOffset occurredAt, AuditRecorded recorded, CancellationToken cancellationToken);
}
