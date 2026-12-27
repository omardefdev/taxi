using Taxi.ArchitectureTests.Sample;

namespace Taxi.ArchitectureTests;

/// <summary>The rules of the layers find every violation of the sample module, and nothing else.</summary>
public class TypeRulesTests
{
    private const string Module = "Taxi.ArchitectureTests.Sample";

    private static readonly IReadOnlyList<TypeUses> Types =
        TypeRules.Load(typeof(SampleModule).Assembly, Module);

    [Fact]
    public void The_direction_of_the_layers_is_checked()
    {
        string[] expected =
        [
            $"{Module}.Api.ApiUsesInfrastructure uses {Module}.Infrastructure.Store",
            $"{Module}.Application.ApplicationUsesApi uses {Module}.Api.Controller",
            $"{Module}.Domain.DomainCatchesInfrastructure uses {Module}.Infrastructure.StoreException",
            $"{Module}.Domain.DomainUsesInfrastructure uses {Module}.Infrastructure.Store",
            $"{Module}.Infrastructure.InfrastructureUsesApi uses {Module}.Api.Controller",
        ];

        Assert.Equal(expected, TypeRules.WrongDirection(Types, Module).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_place_of_a_type_is_checked()
    {
        Assert.Equal([$"{Module}.Helper"], TypeRules.OutsideTheLayers(Types, Module, $"{Module}.SampleModule"));
    }

    [Fact]
    public void The_libraries_of_the_domain_are_checked()
    {
        string[] expected =
        [
            $"{Module}.Domain.DomainUsesPersistence uses Taxi.Persistence.ModuleSchema",
            $"{Module}.Domain.DomainUsesWeb uses Microsoft.AspNetCore.Http.HttpContext",
        ];

        Assert.Equal(expected, TypeRules.DomainUsesTechnology(Types, Module).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_layers_that_may_store_data_are_checked()
    {
        string[] expected =
        [
            $"{Module}.Api.ApiUsesPersistence uses Taxi.Persistence.ModuleSchema",
            $"{Module}.Application.ApplicationUsesDatabase uses Microsoft.EntityFrameworkCore.DbContext",
            $"{Module}.Application.ApplicationUsesStore uses StackExchange.Redis.RedisTimeoutException",
            $"{Module}.Application.ApplicationUsesStore uses StackExchange.Redis.RedisValue",
            $"{Module}.Domain.DomainUsesPersistence uses Taxi.Persistence.ModuleSchema",
        ];

        Assert.Equal(expected, TypeRules.StorageOutsideInfrastructure(Types, Module).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_reading_of_the_clock_is_found()
    {
        string[] expected =
        [
            $"{Module}.Infrastructure.ClockReader.Delayed calls System.DateTime.get_Now",
            $"{Module}.Infrastructure.ClockReader.Id calls System.Guid.CreateVersion7",
            $"{Module}.Infrastructure.ClockReader.Now calls System.DateTimeOffset.get_UtcNow",
            $"{Module}.Infrastructure.ClockReader.System calls System.TimeProvider.get_System",
            $"{Module}.Infrastructure.ClockReader.Ticks calls System.Diagnostics.Stopwatch.GetTimestamp",
        ];

        var readings = ClockRules.Readings(typeof(SampleModule).Assembly.Location)
            .Where(reading => reading.StartsWith(Module, StringComparison.Ordinal));

        Assert.Equal(expected, readings);
    }

    [Fact]
    public void A_second_place_that_sets_the_state_of_a_trip_is_found()
    {
        string[] expected =
        [
            $"{Module}.Domain.SampleTrip..ctor sets it by its field",
            $"{Module}.Domain.SampleTrip.Move sets it by its setter",
            $"{Module}.Domain.SampleTrip.SecondPlace sets it by its setter",
            $"{Module}.Infrastructure.TripWriter.ByEntry sets it by set_CurrentValue",
            $"{Module}.Infrastructure.TripWriter.BySql sets it by SQL",
            $"{Module}.Infrastructure.TripWriter.ByUpdateAsync sets it by ExecuteUpdateAsync",
        ];

        Assert.Equal(expected, TripStateRules.Places(typeof(SampleModule).Assembly.Location, $"{Module}.Domain.SampleTrip"));
    }

    [Fact]
    public void A_type_of_SignalR_is_found()
    {
        string[] expected =
        [
            "Microsoft.AspNetCore.Builder.HubEndpointConventionBuilder",
            "Microsoft.AspNetCore.Builder.HubEndpointRouteBuilderExtensions",
            "Microsoft.AspNetCore.SignalR.Hub",
            "Microsoft.AspNetCore.SignalR.IHubContext`1",
        ];

        Assert.Equal(expected, SignalRRules.TypesIn(typeof(SampleModule).Assembly.Location));
    }

    [Fact]
    public void A_type_of_the_client_of_the_store_is_found_with_the_type_that_names_it()
    {
        string[] expected =
        [
            $"{Module}.Application.ApplicationUsesStore uses StackExchange.Redis.RedisTimeoutException",
            $"{Module}.Application.ApplicationUsesStore uses StackExchange.Redis.RedisValue",
        ];

        Assert.Equal(expected, StoreRules.Uses(typeof(SampleModule).Assembly.Location));
    }
}
