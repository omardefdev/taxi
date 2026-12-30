using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// An account accepted a version of a document (C-06 BR-5). Nobody changes it or deletes it, also not with the account,
/// and the database refuses both. It holds no name and no number.
/// </summary>
internal sealed class Consent
{
    public Guid Id { get; init; }

    public AccountKind AccountKind { get; init; }

    public Guid AccountId { get; init; }

    public DocumentType DocumentType { get; init; }

    public int DocumentNumber { get; init; }

    public DateTimeOffset AcceptedAt { get; init; }
}
