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
        Assert.Equal(
            [$"{Module}.Domain.DomainUsesWeb uses Microsoft.AspNetCore.Http.HttpContext"],
            TypeRules.DomainUsesTechnology(Types, Module));
    }
}
