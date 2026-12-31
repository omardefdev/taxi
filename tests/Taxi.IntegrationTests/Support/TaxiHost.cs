using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Catalog.Infrastructure.Estimates;
using Taxi.Modules.Catalog.Infrastructure.Maps;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Infrastructure;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Infrastructure;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Persistence.Requests;

namespace Taxi.IntegrationTests.Support;

/// <summary>
/// The real host in memory. It runs in the environment <c>Testing</c>, so it does not migrate by
/// itself and does not know the development database. A test adds what it needs with
/// <paramref name="configure"/>, and nothing of that is in the source of the server.
/// </summary>
public class TaxiHost(string connection, Action<IWebHostBuilder>? configure = null) : WebApplicationFactory<Program>
{
    /// <summary>A port that nobody listens on.</summary>
    public const string NoDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Timeout=2";

    /// <summary>
    /// The address of both services of the maps until a test names its played one. Nobody listens there,
    /// so a test that forgot it fails, also on a computer where the real services run.
    /// </summary>
    public const string NoMapService = "http://127.0.0.1:1";

    /// <summary>The address of the map for the clients. The server never asks it, and so no test does.</summary>
    public const string MapOfClients = "https://map.example.test/taxi";

    /// <summary>The first view of a map: a latitude, a longitude and a zoom with a fraction.</summary>
    public const string FirstView = "33.5138,36.2765,11.5";

    /// <summary>The public address of an environment. The browser and the apps of the tests ask under it.</summary>
    public const string PublicAddress = "https://localhost";

    /// <summary>The address of the proxy until a test names its own. Nobody has it.</summary>
    public const string NoProxy = "192.0.2.1";

    /// <summary>The signing key of this run. A constant would be a key in the repository.</summary>
    public static string SigningKey { get; } = NewKey();

    /// <summary>The key of this run that encrypts the keys of the panel.</summary>
    public static string PanelKey { get; } = NewKey();

    public static string NewKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private readonly Lock _making = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Taxi", connection);
        builder.UseSetting("Identity:SigningKeys:Current", SigningKey);
        builder.UseSetting("Identity:PanelKeys:Current", PanelKey);
        builder.UseSetting("Public:Address", PublicAddress);
        builder.UseSetting("Public:Proxy", NoProxy);
        builder.UseSetting("Maps:RouteService", NoMapService);
        builder.UseSetting("Maps:SearchService", NoMapService);
        builder.UseSetting("Maps:MapService", MapOfClients);
        builder.UseSetting("Maps:FirstView", FirstView);
        // Never the addresses of Google, also not when a test brings a key and forgets its played service.
        builder.UseSetting("Push:SignInAddress", NoMapService);
        builder.UseSetting("Push:ServiceAddress", NoMapService);
        builder.ConfigureLogging(logging => logging.ClearProviders());
        // Every worker of the events asks for a connection at the start of a server. Two for each module still
        // compete for an event. The tests of the delivery take the number of the server, in EventHost.
        builder.ConfigureServices(services => services.Configure<EventOptions>(events => events.Workers = 2));
        // A test that needs the deletion of old estimates runs a round itself.
        builder.ConfigureServices(services => services.Configure<EstimateRemovalOptions>(
            removal => removal.Interval = Timeout.InfiniteTimeSpan));
        // The same for the answers that are kept for a request that comes twice.
        builder.ConfigureServices(services => services.Configure<KeptAnswerRemovalOptions>(
            removal => removal.Interval = Timeout.InfiniteTimeSpan));
        // And for the payments that nobody confirmed.
        builder.ConfigureServices(services => services.Configure<LatePaymentOptions>(late => late.Interval = Timeout.InfiniteTimeSpan));
        // And for the drivers who fall silent, in a trip and without one.
        builder.ConfigureServices(services => services.Configure<LostSignalOptions>(lost => lost.Interval = Timeout.InfiniteTimeSpan));
        builder.ConfigureServices(services => services.Configure<PresenceWatchOptions>(watch => watch.Interval = Timeout.InfiniteTimeSpan));
        // And for the searches, which a commit would call as well.
        builder.ConfigureServices(services => services.Configure<SearchWatchOptions>(watch => watch.IsOn = false));
        // And for the notifications.
        builder.ConfigureServices(services => services.Configure<NotificationWatchOptions>(watch =>
            (watch.IsOn, watch.RemovalInterval) = (false, Timeout.InfiniteTimeSpan)));
        // And for the SMS of the trip codes.
        builder.ConfigureServices(services => services.Configure<CodeMessageOptions>(messages => messages.IsOn = false));
        // And for the months of the points.
        builder.ConfigureServices(services => services.Configure<MonthWatchOptions>(watch => watch.Interval = Timeout.InfiniteTimeSpan));
        // And for the compaction of the points.
        builder.ConfigureServices(services => services.Configure<CompactionWatchOptions>(watch => watch.Interval = Timeout.InfiniteTimeSpan));
        // And for the rows that a new database needs. MigrateAsync writes the samples of the documents.
        builder.ConfigureServices(services => services.Configure<FirstRowOptions>(rows => rows.IsOn = false));
        // A batch of locations waits for no other one. LocationWriterTests switches the wait on.
        builder.ConfigureServices(services => services.Configure<LocationWriterOptions>(writer => writer.Waits = false));
        // The practice of the search would be among the calls that a test counts. SearchPracticeTests switches it on.
        builder.ConfigureServices(services => services.Configure<SearchPracticeOptions>(practice => practice.Tries = 0));
        if (connection == NoDatabase)
        {
            // The framework reads the keys of the panel at the start, and would wait for the database.
            builder.ConfigureServices(services => services.PostConfigure<KeyManagementOptions>(
                options => options.XmlRepository = new KeysInMemory()));
        }
        else
        {
            builder.ConfigureServices((context, services) => DatabasePools.AddTo(services, context.Configuration));
        }

        configure?.Invoke(builder);
    }

    /// <summary>A client asks for the public name, also when the host listens on a real port of its own.</summary>
    protected override void ConfigureClient(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Host = new Uri(PublicAddress).Authority;
    }

    /// <summary>
    /// The factory keeps its clients in a list that does not bear two threads. Two clients of one moment could leave an
    /// empty place in it, and the end of the host then failed, long after the test.
    /// </summary>
    public new HttpClient CreateClient()
    {
        lock (_making)
        {
            return base.CreateClient();
        }
    }

    /// <summary>
    /// Applies the migrations, as the command <c>migrate</c> does, and writes the samples of the documents, as a server in
    /// <c>Development</c> does. Without them no rider of a test could finish a registration.
    /// </summary>
    public async Task MigrateAsync(bool writesSamples = true)
    {
        await Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(TestContext.Current.CancellationToken);
        if (!writesSamples)
        {
            return;
        }

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleDocuments>().WriteAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Changes a setting for the whole system, as staff do. This server uses it at once.</summary>
    public async Task SetAsync(string key, string value)
    {
        var version = await TestDatabase.QueryAsync<long>(connection, $"SELECT row_version FROM admin.settings WHERE key = '{key}'");
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingService>()
            .ChangeAsync(new(key, "global", value, version.SingleOrDefault()), TestContext.Current.CancellationToken);
    }
}

/// <summary>Stands for the table of the keys in a host without a database.</summary>
internal sealed class KeysInMemory : IXmlRepository
{
    private readonly List<XElement> _entries = [];

    public IReadOnlyCollection<XElement> GetAllElements() => [.. _entries];

    public void StoreElement(XElement element, string friendlyName) => _entries.Add(element);
}
