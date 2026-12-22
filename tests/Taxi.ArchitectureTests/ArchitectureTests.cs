using System.Reflection;
using Taxi.Host;
using Taxi.Shared;

namespace Taxi.ArchitectureTests;

/// <summary>
/// The rules ARCH-1 to ARCH-10 of PLAN-03 section 3.4 and PLAN-04 section 3.1. The name of a test begins with its rule.
/// The developer guide, docs/dev/README.md, says what each rule means for a new type.
/// </summary>
public class ArchitectureTests
{
    private const string ModulePrefix = "Taxi.Modules.";
    private const string SharedName = "Taxi.Shared";
    private const string PersistenceName = "Taxi.Persistence";
    private const string HostName = "Taxi.Host";

    /// <summary>Found on the disk, so that a tenth project does not escape the rules.</summary>
    public static TheoryData<string> ModuleProjects =>
        [.. ProjectFiles.In("src").Keys.Where(name => name.StartsWith(ModulePrefix, StringComparison.Ordinal))];

    public static TheoryData<string> SourceProjects => [.. ProjectFiles.In("src").Keys];

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_1_a_module_project_references_only_Shared_and_Persistence(string module)
    {
        Assert.Equal([PersistenceName, SharedName], ProjectFiles.In("src")[module].Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ARCH_2_Shared_references_no_project()
    {
        Assert.Empty(ProjectFiles.In("src")[SharedName]);
    }

    [Fact]
    public void ARCH_2_Persistence_references_only_Shared()
    {
        Assert.Equal([SharedName], ProjectFiles.In("src")[PersistenceName]);
    }

    [Fact]
    public void ARCH_2_no_source_project_references_the_host()
    {
        var projects = ProjectFiles.In("src");

        Assert.Contains(HostName, projects.Keys);
        Assert.DoesNotContain(projects, project => project.Value.Contains(HostName, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_3_a_module_assembly_references_no_other_module_and_not_the_host(string module)
    {
        var references = Assembly.Load(module).GetReferencedAssemblies()
            .Select(reference => reference.Name ?? "")
            .Where(name => name.StartsWith("Taxi.", StringComparison.Ordinal));

        Assert.Contains(SharedName, references);
        Assert.DoesNotContain(references, name => name is not (SharedName or PersistenceName));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_4_every_type_is_the_entry_type_or_in_a_layer(string module)
    {
        var types = TypeRules.Load(Assembly.Load(module), module);

        Assert.NotEmpty(types);
        Assert.Empty(TypeRules.OutsideTheLayers(types, module, EntryType(module)));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_4_a_layer_uses_only_the_layers_below_it(string module)
    {
        Assert.Empty(TypeRules.WrongDirection(TypeRules.Load(Assembly.Load(module), module), module));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_5_the_domain_uses_no_web_database_or_cache_library_and_no_Persistence(string module)
    {
        Assert.Empty(TypeRules.DomainUsesTechnology(TypeRules.Load(Assembly.Load(module), module), module));
    }

    [Fact]
    public void ARCH_6_Shared_uses_no_database_or_cache_library()
    {
        var types = TypeRules.Load(typeof(IModule).Assembly, SharedName);

        Assert.NotEmpty(types);
        Assert.Empty(TypeRules.UsesStorage(types));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_7_a_module_has_one_public_entry_type_with_its_own_name(string module)
    {
        var entry = Assert.Single(
            Assembly.Load(module).GetTypes(),
            type => typeof(IModule).IsAssignableFrom(type));

        Assert.True(entry.IsPublic);
        Assert.Equal(EntryType(module), entry.FullName);
        Assert.Equal(module[ModulePrefix.Length..], ((IModule)Activator.CreateInstance(entry)!).Name);
    }

    [Fact]
    public void ARCH_7_the_host_lists_each_module_project_once()
    {
        string[] expected =
        [
            "Identity", "Catalog", "Trips", "Dispatch", "Tracking", "Payments", "Messaging", "Support", "Admin",
        ];

        Assert.Equal(expected, HostModules.All.Select(module => module.Name));
        Assert.Equal(
            HostModules.All.Select(module => module.GetType().Assembly.GetName().Name).Order(StringComparer.Ordinal),
            ProjectFiles.In("src").Keys
                .Where(name => name.StartsWith(ModulePrefix, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_8_only_Infrastructure_and_the_entry_type_store_data(string module)
    {
        Assert.Empty(TypeRules.StorageOutsideInfrastructure(TypeRules.Load(Assembly.Load(module), module), module));
    }

    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void ARCH_10_no_source_project_reads_the_clock(string project)
    {
        // The host hands the clock of the computer to everyone else, in one line of Program.cs.
        string[] expected = project == HostName ? ["Program.<Main>$ calls System.TimeProvider.get_System"] : [];

        Assert.Equal(expected, ClockRules.Readings(Assembly.Load(project).Location));
    }

    private static string EntryType(string module) => $"{module}.{module[ModulePrefix.Length..]}Module";
}
