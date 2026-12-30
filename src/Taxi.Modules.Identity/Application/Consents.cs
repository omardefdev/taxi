using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>What a rider has accepted, and what is missing.</summary>
internal sealed record RiderConsents
{
    /// <summary><c>Active</c> as soon as the account has a name and an acceptance of every document.</summary>
    public required AccountState AccountState { get; init; }

    /// <summary>One entry for each document, in the order in which an app shows them.</summary>
    public required IReadOnlyList<DocumentConsent> Documents { get; init; }
}

/// <summary>Whether an account has accepted the version of a document that is in force.</summary>
internal sealed record DocumentConsent
{
    public required DocumentType Type { get; init; }

    /// <summary>The number of the version in force. Null when the document has none, and then nobody can accept it.</summary>
    public required int? NumberInForce { get; init; }

    public required bool IsAccepted { get; init; }
}

/// <summary>
/// The end of a registration (F-01.2): an account becomes active when it has a name and an acceptance of the version in
/// force of each document. The name and the acceptances come in any order, so both steps end here.
/// </summary>
internal sealed class Registration(IDocumentStore documents, SampleRules samples, IEventPublisher events, TimeProvider clock)
{
    /// <summary>What an account has accepted of what is in force now.</summary>
    public async Task<IReadOnlyList<DocumentConsent>> ReadAsync(Guid riderId, CancellationToken cancellationToken)
    {
        var versions = await documents.ListAsync(cancellationToken);
        var accepted = await documents.ListAcceptedAsync(AccountKind.Rider, riderId, cancellationToken);
        var now = clock.GetUtcNow();
        return
        [
            .. Enum.GetValues<DocumentType>().Select(type =>
            {
                var number = DocumentVersion.InForce(versions, type, now, samples.Count)?.Number;
                return new DocumentConsent { Type = type, NumberInForce = number, IsAccepted = number is { } known && accepted.Contains((type, known)) };
            }),
        ];
    }

    /// <summary>Makes a rider active when nothing is missing. The step that calls it has locked the rider.</summary>
    public void FinishWhenComplete(Rider rider, IReadOnlyList<DocumentConsent> consents)
    {
        if (rider.FinishRegistration(consents.All(consent => consent.IsAccepted)))
        {
            events.PublishChange(new RiderRegistered(rider.Id), rider.Id.ToString(), rider);
        }
    }
}

/// <summary>The acceptance of the documents by a rider (C-06, F-01.2).</summary>
internal sealed class Consents(
    IUnitOfWork work, IAccountStore accounts, IDocumentStore documents, Registration registration, TimeProvider clock)
{
    public async Task<RiderConsents> GetAsync(Caller caller, CancellationToken cancellationToken) =>
        Answer(await accounts.GetRiderAsync(caller.AccountId, cancellationToken), await registration.ReadAsync(caller.AccountId, cancellationToken));

    /// <summary>
    /// Accepts the version that the app showed. A second time changes nothing. When another version is in force by now, the
    /// app reads the document again.
    /// </summary>
    public Task<RiderConsents> AcceptAsync(Caller caller, DocumentType type, int number, CancellationToken cancellationToken) =>
        work.RunAsync<RiderConsents>(
            null,
            async () =>
            {
                // The lock lets the name and the last acceptance come one after the other, and two acceptances as well.
                var rider = await accounts.LockRiderAsync(caller.AccountId, cancellationToken);
                var consents = await registration.ReadAsync(rider.Id, cancellationToken);
                var shown = consents.Single(consent => consent.Type == type);
                if (shown.NumberInForce != number)
                {
                    throw new AppException(CommonErrors.VersionConflict);
                }

                if (!shown.IsAccepted)
                {
                    var now = clock.GetUtcNow();
                    documents.Add(new()
                    {
                        Id = Guid.CreateVersion7(now),
                        AccountKind = AccountKind.Rider,
                        AccountId = rider.Id,
                        DocumentType = type,
                        DocumentNumber = number,
                        AcceptedAt = now,
                    });
                    consents = [.. consents.Select(consent => consent == shown ? shown with { IsAccepted = true } : consent)];
                }

                registration.FinishWhenComplete(rider, consents);
                return Answer(rider, consents);
            },
            cancellationToken);

    private static RiderConsents Answer(Rider rider, IReadOnlyList<DocumentConsent> consents) =>
        new() { AccountState = RiderProfile.StateOf(rider), Documents = consents };
}
