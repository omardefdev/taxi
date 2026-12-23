using Microsoft.EntityFrameworkCore;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>The tables of the schema <c>messaging</c>: the outbox of the module, and no other one yet.</summary>
internal sealed class MessagingDbContext(DbContextOptions<MessagingDbContext> options)
    : ModuleDbContext(options, ModuleNames.Messaging)
{
    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder) => modelBuilder.MapOutbox();
}
