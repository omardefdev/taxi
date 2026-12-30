namespace Taxi.Modules.Identity.Domain;

/// <summary>The documents that a person accepts (C-06 BR-1).</summary>
internal enum DocumentType
{
    /// <summary>The terms of use.</summary>
    Terms,

    PrivacyPolicy,
}

/// <summary>One version of a document, in both languages. Nobody changes it or deletes it, and the database refuses both.</summary>
internal sealed class Document
{
    /// <summary>The most characters of a text in one language.</summary>
    public const int LongestText = 100_000;

    public Guid Id { get; init; }

    public DocumentType Type { get; init; }

    /// <summary>Counts from 1 for each document.</summary>
    public int Number { get; init; }

    /// <summary>Plain text: paragraphs with an empty line between them.</summary>
    public required string TextArabic { get; init; }

    public required string TextEnglish { get; init; }

    public DateTimeOffset InForceFrom { get; init; }

    /// <summary>Whether it is a sample text for trials, and not a text of the company.</summary>
    public bool IsSample { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}

/// <summary>A version of a document without its texts.</summary>
internal sealed record DocumentVersion(DocumentType Type, int Number, DateTimeOffset InForceFrom, bool IsSample)
{
    /// <summary>
    /// The version of a document that is in force at a moment: the one with the highest number whose moment has come. Null
    /// when there is none.
    /// </summary>
    /// <param name="versions">The versions of all documents.</param>
    /// <param name="type">The document.</param>
    /// <param name="moment">The moment.</param>
    /// <param name="samplesCount">Whether a sample can be in force. In production none is.</param>
    public static DocumentVersion? InForce(
        IEnumerable<DocumentVersion> versions, DocumentType type, DateTimeOffset moment, bool samplesCount) =>
        versions.Where(version => version.Type == type && version.InForceFrom <= moment && (samplesCount || !version.IsSample))
            .MaxBy(version => version.Number);
}
