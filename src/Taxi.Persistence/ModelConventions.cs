using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Persistence;

/// <summary>The conventions of every table. The names in snake_case come from <c>UseSnakeCaseNamingConvention</c>.</summary>
internal static class ModelConventions
{
    public static void BeforeTheModel(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTimeOffset>().HaveConversion<UtcTime>();
        configuration.Properties<PhoneNumber>().HaveConversion<PhoneText>();
        configuration.Properties<Language>().HaveConversion<LanguageCode>();
        configuration.ComplexProperties<Money>();
        GeoPoints.Configure(configuration);
        GeoPolygons.Configure(configuration);
    }

    public static void AfterTheModel(ModelBuilder modelBuilder)
    {
        GeoPoints.Configure(modelBuilder);
        GeoPolygons.Configure(modelBuilder);
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            RefuseDateTime(entity);
            StoreNamesOfEnumerations(entity);
            GiveMoneyItsColumns(entity);
            LeaveKeysToTheApplication(entity);
            if (entity.ClrType.IsAssignableTo(typeof(IRowVersioned)))
            {
                entity.FindProperty(nameof(IRowVersioned.RowVersion))!.IsConcurrencyToken = true;
            }
        }
    }

    /// <summary>
    /// The name of the glossary and not its number, so that a row can be read, and a new value
    /// between two others changes no old row.
    /// </summary>
    private static void StoreNamesOfEnumerations(IMutableEntityType entity)
    {
        foreach (var property in entity.GetProperties())
        {
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            if (type.IsEnum && property.GetValueConverter() is null)
            {
                property.SetProviderClrType(typeof(string));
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

    private sealed class PhoneText() : ValueConverter<PhoneNumber, string>(
        number => number.Value,
        text => PhoneNumber.Parse(text));

    private sealed class LanguageCode() : ValueConverter<Language, string>(
        language => Languages.CodeOf(language),
        code => Languages.Parse(code));

    /// <summary><c>timestamptz</c> takes only UTC. Another offset is the same moment, so it is converted.</summary>
    private sealed class UtcTime() : ValueConverter<DateTimeOffset, DateTimeOffset>(
        time => time.ToUniversalTime(),
        time => time);
}
