using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Persistence;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Support;

/// <summary>A context of the tests with its own schema. It shows what every module gets from the base.</summary>
internal sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options) : ModuleDbContext(options, Module)
{
    public const string Module = "Probe";

    public DbSet<ProbeRecord> ProbeRecords => Set<ProbeRecord>();

    public DbSet<ProbeArea> ProbeAreas => Set<ProbeArea>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProbeRecord>();
        modelBuilder.Entity<ProbeArea>();
    }

    /// <summary>The tests have no migrations of their own.</summary>
    public static async Task CreateTablesAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        await context.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(TestContext.Current.CancellationToken);
    }
}

internal sealed class ProbeRecord : IRowVersioned
{
    public Guid Id { get; init; }

    public required string DisplayName { get; set; }

    public DateTimeOffset HappenedAt { get; set; }

    public Money? Fare { get; set; }

    public GeoPoint? Pickup { get; set; }

    public long RowVersion { get; private set; }
}

internal sealed class ProbeArea
{
    public Guid Id { get; init; }

    public required string DisplayName { get; init; }

    public required GeoPolygon Border { get; set; }
}
