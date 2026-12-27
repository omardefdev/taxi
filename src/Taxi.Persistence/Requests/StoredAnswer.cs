using Microsoft.EntityFrameworkCore;

namespace Taxi.Persistence.Requests;

/// <summary>
/// The first answer to a request with a key (PLAN-16 section 3.6). It may hold places of a person, so it goes
/// after the hours of its setting, and it is no record that a log could write.
/// </summary>
internal sealed class StoredAnswer
{
    public required Guid AccountId { get; init; }

    public required string Path { get; init; }

    public required Guid Key { get; init; }

    public required byte[] BodyHash { get; init; }

    public required int Status { get; init; }

    /// <summary>As it was sent. A column of the type jsonb would order the members anew.</summary>
    public required string Body { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}

/// <summary>The table of a module that has a path with a key.</summary>
public static class KeptAnswerTables
{
    internal const string Table = "kept_answers";

    /// <summary>Adds the table to the schema of the module. Call it in <c>ConfigureModel</c>. Nothing else has to be registered.</summary>
    public static ModelBuilder MapKeptAnswers(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredAnswer>(answers =>
        {
            answers.ToTable(Table);
            answers.HasKey(row => new { row.AccountId, row.Path, row.Key });
            // For the removal of the old ones.
            answers.HasIndex(row => row.CreatedAt);
        });
        return modelBuilder;
    }

    /// <summary>Whether the module of this context keeps answers.</summary>
    internal static bool HasKeptAnswers(this DbContext context) => context.Model.FindEntityType(typeof(StoredAnswer)) is not null;
}
