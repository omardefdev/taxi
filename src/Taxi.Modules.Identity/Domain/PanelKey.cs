namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// One entry of the key ring of the panel, as the framework writes it. Its secret part is encrypted
/// with a key of the configuration, so the table alone opens no cookie and no secret.
/// </summary>
internal sealed class PanelKey
{
    public Guid Id { get; init; }

    /// <summary>What the framework calls the entry.</summary>
    public required string Name { get; init; }

    public required string Xml { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}
