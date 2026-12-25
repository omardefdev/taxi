using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>Keeps the records of a kind with names.</summary>
internal abstract class NameStore<TRecord>(CatalogDbContext context) : RecordStore<TRecord>(context), INameStore<TRecord>
    where TRecord : NamedRecord
{
    public Task<bool> IsNameTakenAsync(TRecord record, CancellationToken cancellationToken) => Rows.AnyAsync(
        other => other.Id != record.Id
            && (other.NameArabicForm == record.NameArabicForm
                || (record.NameEnglishForm != null && other.NameEnglishForm == record.NameEnglishForm)),
        cancellationToken);

    /// <summary>The records with a text in one of their names. A sign that a pattern would read is only itself.</summary>
    protected IQueryable<TRecord> Matching(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Rows;
        }

        var form = RecordText.PartOf(text);
        return Rows.Where(record => record.NameArabicForm.Contains(form) || record.NameEnglishForm!.Contains(form));
    }
}
