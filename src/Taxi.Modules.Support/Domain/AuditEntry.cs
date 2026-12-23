namespace Taxi.Modules.Support.Domain;

/// <summary>
/// A row of the audit log. It is written once, and the database refuses to change it, to delete it and
/// to empty the table (C-14 BR-3).
/// </summary>
internal sealed class AuditEntry
{
    /// <summary>The identifier of the event that brought the record.</summary>
    public Guid Id { get; init; }

    /// <summary>When the change was made, and not when the row was written.</summary>
    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>The staff account, or null for the system.</summary>
    public Guid? ActorId { get; init; }

    /// <summary>The user name at that moment. A user name never changes, and an account is never deleted.</summary>
    public string? ActorName { get; init; }

    public required string Action { get; init; }

    public required string SubjectKind { get; init; }

    public required string SubjectId { get; init; }

    /// <summary>The changed fields as JSON, with their values before and after.</summary>
    public required string Changes { get; init; }

    public string? NetworkAddress { get; init; }

    public string? TraceId { get; init; }
}
