using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Admin.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Admin.Infrastructure;

/// <summary>The tables of the schema <c>admin</c>.</summary>
internal sealed class AdminDbContext(DbContextOptions<AdminDbContext> options)
    : ModuleDbContext(options, ModuleNames.Admin)
{
    public DbSet<StoredSetting> Settings => Set<StoredSetting>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredSetting>().HasIndex(setting => new { setting.Key, setting.Scope }).IsUnique();
        modelBuilder.MapEvents();
    }
}
