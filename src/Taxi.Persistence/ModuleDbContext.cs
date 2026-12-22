using Microsoft.EntityFrameworkCore;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;

namespace Taxi.Persistence;

/// <summary>
/// The base of the one database context of a module. It holds the conventions of PLAN-04
/// section 3.2, so a module only names its tables and its own rules.
/// </summary>
/// <param name="options">The options that <c>AddModuleDbContext</c> built.</param>
/// <param name="module">The name of the module, one of <c>ModuleNames</c>.</param>
public abstract class ModuleDbContext(DbContextOptions options, string module) : DbContext(options)
{
    /// <summary>The schema of the module. Every table of the context is in it.</summary>
    public string Schema { get; } = ModuleSchema.Of(module);

    /// <summary>The tables of the module. The name of a table is the name of its <c>DbSet</c> in snake_case.</summary>
    protected abstract void ConfigureModel(ModelBuilder modelBuilder);

    /// <inheritdoc />
    protected sealed override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.BeforeTheModel(configurationBuilder);

    /// <inheritdoc />
    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        ConfigureModel(modelBuilder);
        ModelConventions.AfterTheModel(modelBuilder);
    }

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Use SaveChangesAsync. The server never waits for the database on a thread.");

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        RaiseRowVersions();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException conflict) when (conflict.Entries.Any(entry => entry.Entity is IRowVersioned))
        {
            throw new AppException(CommonErrors.VersionConflict, cause: conflict);
        }
    }

    private void RaiseRowVersions()
    {
        foreach (var entry in ChangeTracker.Entries<IRowVersioned>())
        {
            var version = entry.Property(record => record.RowVersion);
            if (entry.State == EntityState.Added)
            {
                version.CurrentValue = 1;
            }
            else if (entry.State == EntityState.Modified)
            {
                // From the version that was read, so a second try of the same save raises it once.
                version.CurrentValue = version.OriginalValue + 1;
            }
        }
    }
}
