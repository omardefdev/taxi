using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Taxi.Persistence.Events;
using Taxi.Persistence.Requests;
using Taxi.Persistence.Store;
using Taxi.Shared.Audit;
using Taxi.Shared.Events;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;

namespace Taxi.Persistence;

/// <summary>A database context that a module registered.</summary>
/// <param name="Module">The name of the module.</param>
/// <param name="ContextType">The type of its context.</param>
public sealed record ModuleContext(string Module, Type ContextType);

/// <summary>What the host and the modules call to use the database and the fast store.</summary>
public static class PersistenceServices
{
    /// <summary>The name of the connection string: <c>ConnectionStrings:Taxi</c>.</summary>
    public const string ConnectionName = "Taxi";

    private const string HistoryTable = "__ef_migrations_history";

    /// <summary>The connections of the server, which all modules share, the migrations, the events and the kept answers.</summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.TryAddSingleton(CreateDataSource);
        services.TryAddSingleton<DatabaseMigrator>();
        services.TryAddSingleton<DatabaseReadiness>();
        services.TryAddSingleton(CreateStore);
        services.TryAddSingleton<EventSignal>();
        services.TryAddSingleton<EventSignalInterceptor>();
        services.TryAddSingleton<EventDelivery>();
        services.TryAddScoped<Outboxes>();
        services.TryAddScoped<IEventPublisher, EventPublisher>();
        services.TryAddScoped<IAuditLog, AuditLog>();
        services.TryAddScoped<IRealtimeOutbox, RealtimeOutbox>();
        services.TryAddScoped<IKeptAnswers, KeptAnswers>();
        services.TryAddScoped<KeptAnswerRemoval>();
        // Before the events, because a handler may ask the store.
        services.AddHostedService<FastStoreWatch>();
        services.AddHostedService<EventDispatcher>();
        services.AddHostedService<KeptAnswerRemover>();
        return services;
    }

    /// <summary>
    /// Registers the one database context of a module. The migrations and the dispatcher of events
    /// learn of the context here and nowhere else.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services, string module)
        where TContext : ModuleDbContext
    {
        services.AddPersistence();
        services.AddSingleton(new ModuleContext(module, typeof(TContext)));
        services.AddDbContext<TContext>((provider, options) => options
            .UseNpgsql(
                provider.GetRequiredService<NpgsqlDataSource>(),
                npgsql => npgsql
                    .UseNetTopologySuite()
                    .MigrationsHistoryTable(HistoryTable, ModuleSchema.Of(module)))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(provider.GetRequiredService<EventSignalInterceptor>()));
        return services;
    }

    private static FastStore CreateStore(IServiceProvider provider) => new(
        provider.GetRequiredService<IConfiguration>(),
        provider.GetRequiredService<IOptions<FastStoreOptions>>(),
        provider.GetRequiredService<TimeProvider>(),
        provider.GetRequiredService<ILogger<FastStore>>());

    private static NpgsqlDataSource CreateDataSource(IServiceProvider provider)
    {
        var connection = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                $"The setting ConnectionStrings:{ConnectionName} is missing. See docs/dev/README.md.");
        }

        var builder = Read(connection);
        builder.UseNetTopologySuite();
        return builder.Build();
    }

    /// <summary>The library names the part that it does not understand, and that could be a part of the password.</summary>
    private static NpgsqlDataSourceBuilder Read(string connection)
    {
        try
        {
            return new(connection);
        }
        catch (Exception failure) when (failure is ArgumentException or FormatException)
        {
            throw new InvalidOperationException(
                $"The setting ConnectionStrings:{ConnectionName} is no connection string. See docs/dev/README.md.");
        }
    }
}
