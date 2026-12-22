using Microsoft.EntityFrameworkCore;
using Taxi.Persistence;
using Taxi.Shared;

namespace Taxi.Modules.Admin.Infrastructure;

/// <summary>The tables of the schema <c>admin</c>.</summary>
internal sealed class AdminDbContext(DbContextOptions<AdminDbContext> options)
    : ModuleDbContext(options, ModuleNames.Admin)
{
    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
    }
}
