using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Domain;

/// <summary>A value that a person has set. A setting without a row has its default.</summary>
internal sealed class StoredSetting : IRowVersioned
{
    public Guid Id { get; init; }

    public required string Key { get; init; }

    public required string Scope { get; init; }

    public required string Value { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public long RowVersion { get; private set; }
}
