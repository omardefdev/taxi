using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the versions in <c>identity.documents</c> and the acceptances in <c>identity.consents</c>.</summary>
internal sealed class DocumentStore(IdentityDbContext context) : IDocumentStore
{
    public async Task<IReadOnlyList<DocumentVersion>> ListAsync(CancellationToken cancellationToken) =>
        await context.Documents
            .Select(version => new DocumentVersion(version.Type, version.Number, version.InForceFrom, version.IsSample))
            .ToListAsync(cancellationToken);

    public Task<string> GetTextAsync(DocumentType type, int number, Language language, CancellationToken cancellationToken) =>
        context.Documents
            .Where(version => version.Type == type && version.Number == number)
            .Select(version => language == Language.Arabic ? version.TextArabic : version.TextEnglish)
            .SingleAsync(cancellationToken);

    public async Task<bool> AddFirstAsync(Document document, CancellationToken cancellationToken)
    {
        var type = document.Type.ToString();
        return await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO identity.documents (id, type, number, text_arabic, text_english, in_force_from, is_sample, created_at)
            SELECT {document.Id}, {type}, {document.Number}, {document.TextArabic}, {document.TextEnglish}, {document.InForceFrom}, {document.IsSample}, {document.CreatedAt}
            WHERE NOT EXISTS (SELECT 1 FROM identity.documents WHERE type = {type})
            ON CONFLICT (type, number) DO NOTHING
            """,
            cancellationToken) == 1;
    }

    public async Task<IReadOnlyList<(DocumentType Type, int Number)>> ListAcceptedAsync(
        AccountKind kind, Guid accountId, CancellationToken cancellationToken) =>
        [
            .. (await context.Consents
                .Where(consent => consent.AccountKind == kind && consent.AccountId == accountId)
                .Select(consent => new { consent.DocumentType, consent.DocumentNumber })
                .ToListAsync(cancellationToken))
                .Select(consent => (consent.DocumentType, consent.DocumentNumber)),
        ];

    public void Add(Consent consent) => context.Consents.Add(consent);
}
