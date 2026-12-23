using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Support.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Support.Infrastructure;

/// <summary>The tables of the schema <c>support</c>.</summary>
internal sealed class SupportDbContext(DbContextOptions<SupportDbContext> options)
    : ModuleDbContext(options, ModuleNames.Support)
{
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditEntry>(entry =>
        {
            entry.Property(row => row.Changes).HasColumnType("jsonb");
            // One index for each filter of the log, and the time behind it, because the newest entry is read first.
            entry.HasIndex(row => row.OccurredAt);
            entry.HasIndex(row => new { row.ActorId, row.OccurredAt });
            entry.HasIndex(row => new { row.Action, row.OccurredAt });
            entry.HasIndex(row => new { row.SubjectKind, row.SubjectId, row.OccurredAt });
        });
        modelBuilder.MapEvents();
    }
}
