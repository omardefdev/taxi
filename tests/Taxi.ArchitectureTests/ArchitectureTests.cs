using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Host;
using Taxi.Persistence;
using Taxi.Shared;

namespace Taxi.ArchitectureTests;

/// <summary>
/// The rules ARCH-1 to ARCH-10 of PLAN-03 section 3.4 and PLAN-04 section 3.1, ARCH-13 of PLAN-08 section 3.12, and
/// ARCH-14 of PLAN-17 section 3.16.
/// The name of a test begins with its rule.
/// ARCH-11 and ARCH-12 ask the running server, so they are in <c>PanelRuleTests</c> of the integration tests.
/// The developer guide, docs/dev/README.md, says what each rule means for a new type.
/// </summary>
public class ArchitectureTests
{
    private const string ModulePrefix = "Taxi.Modules.";
    private const string SharedName = "Taxi.Shared";
    private const string PersistenceName = "Taxi.Persistence";
    private const string HostName = "Taxi.Host";
    private const string MessagingName = ModulePrefix + "Messaging";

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
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_9_a_module_has_at_most_one_context_and_registers_it(string module)
    {
        var contexts = Assembly.Load(module).GetTypes().Where(type => type.IsAssignableTo(typeof(DbContext))).ToList();
        using var services = Services(module);

        var registered = services.GetServices<ModuleContext>().ToList();

        Assert.True(contexts.Count <= 1, "More than one context: " + string.Join(", ", contexts));
        Assert.Equal(contexts, registered.Select(context => context.ContextType));
        Assert.All(registered, context => Assert.Equal(module[ModulePrefix.Length..], context.Module));
    }

    [Theory]
    [MemberData(nameof(ModuleProjects))]
    public void ARCH_9_every_table_is_in_the_schema_of_the_module(string module)
    {
        using var services = Services(module);
        using var scope = services.CreateScope();
        var schema = module[ModulePrefix.Length..].ToLowerInvariant();

        foreach (var registered in services.GetServices<ModuleContext>())
        {
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(registered.ContextType);
            var model = context.GetService<IDesignTimeModel>().Model;

            Assert.Equal(schema, model.GetDefaultSchema());
            Assert.Equal([], TablesOutside(model, schema));
        }
    }

    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void ARCH_10_no_source_project_reads_the_clock(string project)
    {
        // The host hands the clock of the computer to everyone else, in one line of Program.cs.
        string[] expected = project == HostName ? ["Program.<Main>$ calls System.TimeProvider.get_System"] : [];

        Assert.Equal(expected, ClockRules.Readings(Assembly.Load(project).Location));
    }

    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void ARCH_13_only_Messaging_and_the_host_use_a_type_of_SignalR(string project)
    {
        if (project is not (MessagingName or HostName))
        {
            Assert.Empty(SignalRRules.TypesIn(Assembly.Load(project).Location));
        }
    }

    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void ARCH_14_only_the_base_the_host_an_Infrastructure_and_Messaging_name_a_type_of_the_store(string project)
    {
        if (project is not (PersistenceName or HostName or MessagingName))
        {
            // Shared has no layers, so nothing of it is allowed.
            Assert.All(StoreRules.Uses(Assembly.Load(project).Location), use => Assert.StartsWith(
                project == SharedName ? "nothing" : $"{project}.Infrastructure.", use, StringComparison.Ordinal));
        }
    }

    /// <summary>The rule of the trip lifecycle that has no number: nothing but the one function moves a trip.</summary>
    [Theory]
    [MemberData(nameof(SourceProjects))]
    public void Only_one_function_sets_the_state_of_a_trip(string project)
    {
        const string Trips = ModulePrefix + "Trips";
        string[] expected = project == Trips ? [$"{Trips}.Domain.Trip.Take sets it by its setter"] : [];

        Assert.Equal(expected, TripStateRules.Places(Assembly.Load(project).Location, $"{Trips}.Domain.Trip"));
    }

    /// <summary>The services of one module, as the host adds them. Nothing connects to the database.</summary>
    private static ServiceProvider Services(string module)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Taxi", "Host=nowhere.invalid")])
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(TimeProvider.System);
        ((IModule)Activator.CreateInstance(Assembly.Load(module).GetType(EntryType(module))!)!)
            .AddServices(services, configuration);
        return services.BuildServiceProvider();
    }

    private static IEnumerable<string> TablesOutside(IModel model, string schema)
    {
        var relational = model.GetRelationalModel();
        return relational.Tables.Select(table => (table.Schema, table.Name))
            .Concat(relational.Views.Select(view => (view.Schema, view.Name)))
            .Concat(relational.Functions.Select(function => (function.Schema, function.Name)))
            .Concat(model.GetSequences().Select(sequence => (sequence.Schema, sequence.Name)))
            .Where(item => item.Schema != schema)
            .Select(item => $"{item.Schema}.{item.Name}");
    }

    private static string EntryType(string module) => $"{module}.{module[ModulePrefix.Length..]}Module";
}
