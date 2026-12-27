using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Payments.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Payments.Infrastructure;

/// <summary>The tables of the schema <c>payments</c>.</summary>
internal sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : ModuleDbContext(options, ModuleNames.Payments)
{
    public DbSet<Payment> Payments => Set<Payment>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(payments =>
        {
            // A trip has one payment, whatever happens to the events (F-09 BR-2).
            payments.HasIndex(payment => payment.TripId).IsUnique();
            payments.Property(payment => payment.Currency).HasColumnType("character(3)");
            payments.Property(payment => payment.DueAmount).HasColumnType("numeric(18,2)");
            payments.Property(payment => payment.ReceivedAmount).HasColumnType("numeric(18,2)");
            payments.Property(payment => payment.UncollectedAmount).HasColumnType("numeric(18,2)");
        });
        modelBuilder.MapEvents();
    }
}
