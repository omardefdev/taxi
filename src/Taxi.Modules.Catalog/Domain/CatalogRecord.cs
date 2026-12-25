using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>A record that staff edit in the panel (PLAN-14 section 3.2).</summary>
internal abstract class CatalogRecord : IRowVersioned
{
    public required Guid Id { get; init; }

    /// <summary>The newest first, and between two of one moment by the identifier.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; set; }

    public long RowVersion { get; private set; }

    /// <summary>Every field that staff can change, as the audit log writes it. Null stands for no value.</summary>
    public abstract IReadOnlyList<(string Field, string? Value)> Values { get; }
}
