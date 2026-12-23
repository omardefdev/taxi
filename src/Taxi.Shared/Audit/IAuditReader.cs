using Taxi.Shared.Staff;

namespace Taxi.Shared.Audit;

/// <summary>Reads the audit log. Nothing changes it.</summary>
public interface IAuditReader
{
    /// <summary>
    /// The entries that a filter finds, the newest first. Fails with <c>common.permission_denied</c>
    /// for a caller without <c>perm.support.audit.view</c>.
    /// </summary>
    Task<AuditPage> ReadAsync(StaffCaller reader, AuditFilter filter, CancellationToken cancellationToken);
}

/// <summary>Which entries to read. What is null does not count.</summary>
public sealed record AuditFilter
{
    public const int LargestPage = 100;

    /// <summary>The staff account that did something.</summary>
    public Guid? ActorId { get; init; }

    public string? Action { get; init; }

    public string? SubjectKind { get; init; }

    /// <summary>One record. It needs <see cref="SubjectKind"/>.</summary>
    public string? SubjectId { get; init; }

    /// <summary>The first moment of the period.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>The first moment after the period.</summary>
    public DateTimeOffset? Until { get; init; }

    /// <summary>1 is the first page.</summary>
    public int Page { get; init; } = 1;

    /// <summary>At most <see cref="LargestPage"/>.</summary>
    public int PageSize { get; init; } = 50;
}

/// <param name="Entries">The entries of this page.</param>
/// <param name="Total">How many the filter finds on all pages.</param>
public sealed record AuditPage(IReadOnlyList<AuditEntryView> Entries, long Total);

/// <summary>An entry of the log. It is no record, because its values can be names and phone numbers.</summary>
public sealed class AuditEntryView
{
    public required Guid Id { get; init; }

    /// <summary>When the change was made.</summary>
    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>The staff account, or null for the system.</summary>
    public required Guid? ActorId { get; init; }

    /// <summary>The user name of that account, or null for the system.</summary>
    public required string? ActorName { get; init; }

    public required string Action { get; init; }

    public required string SubjectKind { get; init; }

    public required string SubjectId { get; init; }

    /// <summary>
    /// A field of the kind <see cref="AuditValueKind.Phone"/> has the whole number. Whoever shows it
    /// masks it for a reader without <c>perm.identity.contact.view</c>.
    /// </summary>
    public required IReadOnlyList<AuditChange> Changes { get; init; }

    /// <summary>Null when no request caused the change.</summary>
    public required string? NetworkAddress { get; init; }

    /// <summary>Connects the entry with the lines of the log.</summary>
    public required string? TraceId { get; init; }
}
