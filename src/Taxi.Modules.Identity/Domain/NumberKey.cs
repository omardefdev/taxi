namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// The key without which no number fingerprint is made or matched. The table has one row at the most, and its value is
/// protected by the keys of the panel.
/// </summary>
internal sealed class NumberKey
{
    /// <summary>The identifier of the one row.</summary>
    public const int TheOne = 1;

    public int Id { get; init; } = TheOne;

    public required byte[] ProtectedKey { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
