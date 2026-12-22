using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Taxi.Shared.Primitives;

namespace Taxi.Persistence;

/// <summary>The conventions of every table. The names in snake_case come from <c>UseSnakeCaseNamingConvention</c>.</summary>
internal static class ModelConventions
{
    public static void BeforeTheModel(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTimeOffset>().HaveConversion<UtcTime>();
        configuration.ComplexProperties<Money>();
        GeoPoints.Configure(configuration);
    }

    public static void AfterTheModel(ModelBuilder modelBuilder)
    {
        GeoPoints.Configure(modelBuilder);
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            RefuseDateTime(entity);
            GiveMoneyItsColumns(entity);
            LeaveKeysToTheApplication(entity);
            if (entity.ClrType.IsAssignableTo(typeof(IRowVersioned)))
            {
                entity.FindProperty(nameof(IRowVersioned.RowVersion))!.IsConcurrencyToken = true;
            }
        }
    }

    /// <summary>The application makes the UUID v7. A forgotten key fails, and is not replaced in silence.</summary>
    private static void LeaveKeysToTheApplication(IMutableEntityType entity)
    {
        foreach (var property in entity.GetKeys().SelectMany(key => key.Properties))
        {
            if (property.ClrType == typeof(Guid))
            {
                property.ValueGenerated = ValueGenerated.Never;
            }
        }
    }

    /// <summary>An amount is <c>numeric(18,2)</c>, and its currency three letters.</summary>
    private static void GiveMoneyItsColumns(IMutableTypeBase type)
    {
        foreach (var complex in type.GetComplexProperties().Select(property => property.ComplexType))
        {
            if (complex.ClrType == typeof(Money))
            {
                complex.FindProperty(nameof(Money.Amount))!.SetColumnType("numeric(18,2)");
                complex.FindProperty(nameof(Money.Currency))!.SetColumnType("character(3)");
            }

            GiveMoneyItsColumns(complex);
        }
    }

    /// <summary>A <see cref="DateTime"/> does not say which time it means.</summary>
    private static void RefuseDateTime(IMutableTypeBase type)
    {
        foreach (var property in type.GetProperties())
        {
            if ((Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) == typeof(DateTime))
            {
                throw new InvalidOperationException(
                    $"{type.DisplayName()}.{property.Name} is a DateTime. Use DateTimeOffset, which is stored in UTC.");
            }
        }

        foreach (var complex in type.GetComplexProperties())
        {
            RefuseDateTime(complex.ComplexType);
        }
    }

    /// <summary><c>timestamptz</c> takes only UTC. Another offset is the same moment, so it is converted.</summary>
    private sealed class UtcTime() : ValueConverter<DateTimeOffset, DateTimeOffset>(
        time => time.ToUniversalTime(),
        time => time);
}
