using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>Whether a sample text counts as in force on this server.</summary>
internal sealed record SampleRules(bool AreWritten, bool Count);

/// <summary>The versions of the documents, and who accepted them.</summary>
internal interface IDocumentStore
{
    /// <summary>Every version of every document, without its texts.</summary>
    Task<IReadOnlyList<DocumentVersion>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The text of a version in one language.</summary>
    Task<string> GetTextAsync(DocumentType type, int number, Language language, CancellationToken cancellationToken);

    /// <summary>
    /// Writes version 1 of a document, unless the document has a version already. Two servers that do it at one moment
    /// write it once. Returns whether this call wrote it.
    /// </summary>
    Task<bool> AddFirstAsync(Document document, CancellationToken cancellationToken);

    /// <summary>What an account has accepted.</summary>
    Task<IReadOnlyList<(DocumentType Type, int Number)>> ListAcceptedAsync(
        AccountKind kind, Guid accountId, CancellationToken cancellationToken);

    void Add(Consent consent);
}

/// <summary>The version of a document that is in force, with its text in the language of the request.</summary>
internal sealed record DocumentInForce
{
    public required DocumentType Type { get; init; }

    /// <summary>The number of the version. An acceptance names it.</summary>
    public required int Number { get; init; }

    public required DateTimeOffset InForceFrom { get; init; }

    /// <summary>True for a sample text for trials, which binds nobody.</summary>
    public required bool IsSample { get; init; }

    /// <summary>Plain text: paragraphs with an empty line between them.</summary>
    public required string Text { get; init; }
}

/// <summary>Answers with the terms of use and the privacy policy (C-06).</summary>
internal sealed class Documents(IDocumentStore store, SampleRules samples, TimeProvider clock)
{
    public async Task<DocumentInForce> GetAsync(DocumentType type, Language language, CancellationToken cancellationToken)
    {
        var version = DocumentVersion.InForce(await store.ListAsync(cancellationToken), type, clock.GetUtcNow(), samples.Count)
            ?? throw new AppException(CommonErrors.NotFound);
        return new()
        {
            Type = type,
            Number = version.Number,
            InForceFrom = version.InForceFrom,
            IsSample = version.IsSample,
            Text = await store.GetTextAsync(type, version.Number, language, cancellationToken),
        };
    }
}
