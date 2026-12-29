using System.Globalization;
using System.Text;
using Taxi.Host.Deployment;
using Taxi.Persistence;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Maps;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;
using Taxi.Shared.Tracking;

namespace Taxi.Host;

/// <summary>What the host does beside serving requests.</summary>
internal static partial class HostCommands
{
    /// <summary>Applies the pending migrations of all modules and ends.</summary>
    public const string Migrate = "migrate";

    /// <summary>
    /// Says how many migrations are pending, applies them when it reads the line <c>go</c>, and ends. A release starts it
    /// while the server of before still runs, because on a small host the start of this program takes longer than the
    /// migrations. When its input ends without the word, nothing has changed.
    /// </summary>
    public const string MigrateWhenTold = "migrate-when-told";

    /// <summary>
    /// Creates the account of a driver from a phone number and a name, and ends. It serves the time
    /// before the panel, so <c>Production</c> refuses it.
    /// </summary>
    public const string AddDriver = "add-driver";

    /// <summary>
    /// Says with which vehicle a driver works, or that he has none, and ends. It serves the time before the page of
    /// the drivers, so <c>Production</c> refuses it.
    /// </summary>
    public const string SetVehicle = "set-vehicle";

    /// <summary>
    /// Makes the records of the catalog that the trial of a whole trip needs, and gives a driver its vehicle, or switches
    /// them off again, and ends. No company offers them, so <c>Production</c> refuses it.
    /// </summary>
    public const string TrialRecords = "trial-catalog";

    /// <summary>
    /// Creates the account of a staff member and prints the setup link, and ends. It brings the first
    /// administrator into a new installation, and the administration back when nobody can sign in, so
    /// every environment allows it. Whoever may run it can read the database already.
    /// </summary>
    public const string AddStaff = "add-staff";

    /// <summary>
    /// Sends <c>ChannelTested</c> to one rider or one driver as a module would, and ends. It only stores
    /// the message. The server that runs delivers it. It is for developers and trials, so
    /// <c>Production</c> refuses it.
    /// </summary>
    public const string SendTestEvent = "send-test-event";

    /// <summary>
    /// Prints how many locations of a driver arrived in a span of time, and how late, and ends. It
    /// prints no place. It is for developers, trials and gate G0, so <c>Production</c> refuses it.
    /// </summary>
    public const string LocationReport = "location-report";

    /// <summary>
    /// Adds the places of a file to the places table, and ends. The three commands of the places serve the
    /// team until the panel has the page S-A-14, so every environment allows them. Whoever may run them can
    /// change the database already.
    /// </summary>
    public const string AddPlaces = "add-places";

    /// <summary>Prints every place of the places table, and ends.</summary>
    public const string ListPlaces = "list-places";

    /// <summary>Removes one place of the places table, and ends.</summary>
    public const string RemovePlace = "remove-place";

    /// <summary>
    /// Asks the server that runs beside it in the same container whether it is ready, and ends. The image has
    /// no shell and no other program that could ask. It waits some seconds for a server that is not ready yet: a new
    /// start of this program each second would take the processor from the server that starts.
    /// </summary>
    public const string Ready = "ready";

    /// <summary>In place of a plate it takes the vehicle of a driver away.</summary>
    private const string NoVehicle = "none";

    /// <summary>In place of a driver it switches the records of the trial off.</summary>
    private const string Off = "off";

    /// <summary>The word that <c>migrate-when-told</c> waits for.</summary>
    private const string Go = "go";

    /// <summary>The engine ends a check after the 10 seconds of deploy/compose.yaml, and the start of this program takes its part.</summary>
    private static readonly TimeSpan PatienceOfReady = TimeSpan.FromSeconds(5);

    /// <summary>A release that was killed says nothing any more. Its program must not wait for ever.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(15);

    /// <summary>More wrong lines of a file are only counted.</summary>
    private const int MostProblems = 20;

    /// <summary>Every command.</summary>
    public static readonly string[] All =
    [
        Migrate, MigrateWhenTold, AddDriver, SetVehicle, TrialRecords, AddStaff, SendTestEvent, LocationReport, AddPlaces, ListPlaces,
        RemovePlace, Ready,
    ];

    /// <summary>Returns the exit code of the process: 0 when the server says that it is ready.</summary>
    /// <param name="arguments">The command line: the command, and the port when it is not that of the image.</param>
    /// <param name="patience">How long it waits for a server that is not ready, when it is not the usual time.</param>
    public static async Task<int> AskReadyAsync(IReadOnlyList<string> arguments, TimeSpan? patience = null)
    {
        if (!ushort.TryParse(WordsOf(arguments).ElementAtOrDefault(0) ?? "8080", NumberStyles.None, CultureInfo.InvariantCulture, out var port))
        {
            return await RefuseAsync($"Usage: {Ready} [<port>]");
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var address = new Uri(string.Create(CultureInfo.InvariantCulture, $"http://127.0.0.1:{port}{HealthEndpoints.Ready}"));
        using var end = new CancellationTokenSource(patience ?? PatienceOfReady);
        while (!await IsReadyAsync(client, address))
        {
            if (end.IsCancellationRequested)
            {
                return 1;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }

        return 0;
    }

    private static async Task<bool> IsReadyAsync(HttpClient client, Uri address)
    {
        try
        {
            using var answer = await client.GetAsync(address);
            return answer.IsSuccessStatusCode;
        }
        catch (Exception failure) when (failure is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    /// <summary>Returns the exit code of the process: 0 when every module is up to date.</summary>
    public static Task<int> MigrateAsync(this WebApplication app) => MigrateAsync(app, async migrator =>
    {
        await migrator.MigrateAsync(CancellationToken.None);
        return 0;
    });

    /// <summary>Returns the exit code of the process: 0 when every module is up to date.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="input">Where the word comes from.</param>
    /// <param name="output">Where the number goes, in a line of its own.</param>
    public static Task<int> MigrateWhenToldAsync(this WebApplication app, TextReader input, TextWriter output) => MigrateAsync(app, async migrator =>
    {
        var pending = await migrator.CountPendingAsync(CancellationToken.None);
        await output.WriteLineAsync($"Pending migrations: {pending}");
        if (pending == 0)
        {
            return 0;
        }

        // The console reads a line only as a whole, and nothing can end that.
        if (await Task.Run(input.ReadLine).WaitAsync(LongestWait) != Go)
        {
            await output.WriteLineAsync("Nobody said go. Nothing was changed.");
            return 1;
        }

        await migrator.MigrateAsync(CancellationToken.None);
        return 0;
    });

    private static async Task<int> MigrateAsync(WebApplication app, Func<DatabaseMigrator, Task<int>> command)
    {
        try
        {
            return await command(app.Services.GetRequiredService<DatabaseMigrator>());
        }
#pragma warning disable CA1031 // The process ends here, and the exit code tells the caller.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            LogMigrationFailed(app.Logger, failure);
            return 1;
        }
    }

    /// <summary>Returns the exit code of the process: 0 when the driver can sign in.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command, the phone number, and the name in one or more words.</param>
    public static async Task<int> AddDriverAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (app.Environment.IsProduction())
        {
            return await RefuseAsync($"{AddDriver} is refused in Production. Staff create a driver in the panel.");
        }

        var words = WordsOf(arguments);
        if (words.Count < 2)
        {
            return await RefuseAsync($"Usage: {AddDriver} <phone number> <name>");
        }

        return await RunAsync(app, async services =>
        {
            var id = await services.GetRequiredService<IDriverAccounts>()
                .CreateAsync(words[0], string.Join(' ', words.Skip(1)), Language.Arabic, CancellationToken.None);
            await Console.Out.WriteLineAsync($"The driver {id} can sign in now.");
            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when the driver has this vehicle, or none.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command, the phone number, and the plate in one or more words or <c>none</c>.</param>
    public static async Task<int> SetVehicleAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (app.Environment.IsProduction())
        {
            return await RefuseAsync($"{SetVehicle} is refused in Production.");
        }

        var words = WordsOf(arguments);
        if (words.Count < 2)
        {
            return await RefuseAsync($"Usage: {SetVehicle} <phone number> <plate>|{NoVehicle}");
        }

        return await RunAsync(app, async services =>
        {
            if (await services.GetRequiredService<IAccountSearch>().FindAsync(AccountKind.Driver, words[0], CancellationToken.None) is not { } driver)
            {
                return await RefuseAsync("No driver has this number.");
            }

            var plate = string.Join(' ', words.Skip(1));
            var vehicle = plate == NoVehicle ? null : await services.GetRequiredService<IVehicles>().FindByPlateAsync(plate, CancellationToken.None);
            if (vehicle is null && plate != NoVehicle)
            {
                return await RefuseAsync("No active vehicle has this plate.");
            }

            await services.GetRequiredService<IDriverVehicles>().SetAsync(Actor.System, driver, vehicle?.Id, CancellationToken.None);

            // A plate may have letters, as the name of a place has.
            Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            await Console.Out.WriteLineAsync(
                vehicle is null ? $"The driver {driver} has no vehicle now." : $"The driver {driver} works with the vehicle {vehicle.Plate} now.");
            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when the records are there, or switched off.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command, and the phone number and the pickup point or <c>off</c>.</param>
    public static async Task<int> TrialCatalogAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (app.Environment.IsProduction())
        {
            return await RefuseAsync($"{TrialRecords} is refused in Production.");
        }

        var words = WordsOf(arguments);
        if (words is [Off])
        {
            return await RunAsync(app, async services =>
            {
                var count = await ActivatorUtilities.CreateInstance<TrialCatalog>(services).SwitchOffAsync(CancellationToken.None);
                await Console.Out.WriteLineAsync($"Records of the trial that were on: {count}. All of them are off now.");
                return 0;
            });
        }

        if (words is not [var phone, var latitude, var longitude] || ReadPoint(latitude, longitude) is not { } pickup)
        {
            return await RefuseAsync(
                $"""
                Usage: {TrialRecords} <phone number of a driver> <latitude> <longitude>
                   or: {TrialRecords} {Off}
                The two numbers are the pickup point of the trial. {Off} hides its service type, its vehicle and its zone again.
                """);
        }

        return await RunAsync(app, async services =>
        {
            if (await services.GetRequiredService<IAccountSearch>().FindAsync(AccountKind.Driver, phone, CancellationToken.None) is not { } driver)
            {
                return await RefuseAsync("No driver has this number.");
            }

            var records = await ActivatorUtilities.CreateInstance<TrialCatalog>(services).SwitchOnAsync(driver, pickup, CancellationToken.None);
            await Console.Out.WriteLineAsync(
                $"New or switched on records of the trial: {records.Made}. The fare rule counts from {records.CountsFrom.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss'Z'} on.");
            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when the account exists.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command, the user name, the roles with commas, and the name in one or more words.</param>
    public static async Task<int> AddStaffAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        var words = WordsOf(arguments);
        if (words.Count < 3)
        {
            return await RefuseAsync($"Usage: {AddStaff} <user name> <role>[,<role>] <name>. For example: {AddStaff} sara SystemAdmin Sara Haddad");
        }

        return await RunAsync(app, async services =>
        {
            // Before the account exists, because its link is shown once.
            var address = AddressOf(app);
            var known = await services.GetRequiredService<IStaffRoles>().ListAsync(Actor.System, CancellationToken.None);
            var wanted = words[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var roles = wanted.Select(name => known.FirstOrDefault(role => IsNamed(role, name))).ToList();
            if (roles.Count == 0 || roles.Contains(null))
            {
                return await RefuseAsync($"Unknown role. There are: {string.Join(", ", known.Select(role => role.Initial ?? $"\"{role.Name.English}\""))}");
            }

            var form = new StaffAccountForm
            {
                UserName = words[0],
                Name = string.Join(' ', words.Skip(2)),
                Language = Language.Arabic,
                Roles = [.. roles.Select(role => role!.Id).Distinct()],
            };
            var account = await services.GetRequiredService<IStaffAccounts>().CreateAsync(Actor.System, form, CancellationToken.None);
            await Console.Out.WriteLineAsync(
                $"""
                The account {form.UserName} exists. Its owner opens this link once, within 72 hours, to set the password and the authenticator app:
                {address}{PanelRoutes.Setup.Replace("{token}", account.Link.Token, StringComparison.Ordinal)}
                """);
            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when the message is stored.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command, <c>rider</c> or <c>driver</c>, the phone number, and a note in any number of words.</param>
    public static async Task<int> SendTestEventAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (app.Environment.IsProduction())
        {
            return await RefuseAsync($"{SendTestEvent} is refused in Production.");
        }

        var words = WordsOf(arguments);
        if (words is not ["rider" or "driver", _, ..])
        {
            return await RefuseAsync($"Usage: {SendTestEvent} rider|driver <phone number> [<note>]");
        }

        var kind = words[0] == "rider" ? AccountKind.Rider : AccountKind.Driver;
        return await RunAsync(app, async services =>
        {
            if (await services.GetRequiredService<IAccountSearch>().FindAsync(kind, words[1], CancellationToken.None) is not { } account)
            {
                return await RefuseAsync($"No {words[0]} has this number.");
            }

            var receiver = kind == AccountKind.Rider ? RealtimeReceiver.Rider(account) : RealtimeReceiver.Driver(account);
            await services.GetRequiredService<IChannelTest>().SendAsync(receiver, string.Join(' ', words.Skip(2)), CancellationToken.None);
            await Console.Out.WriteLineAsync($"The event is stored. The running server sends it to the open connections of the {words[0]} {account}.");
            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when the report is printed, whatever it says.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">
    /// The command line: the command, the phone number, the span as two times or as <c>last</c> and a
    /// number of minutes, and the seconds in which one point is expected.
    /// </param>
    public static async Task<int> LocationReportAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (app.Environment.IsProduction())
        {
            return await RefuseAsync($"{LocationReport} is refused in Production.");
        }

        var words = WordsOf(arguments);
        if (words.Count is not (3 or 4)
            || SpanOf(words[1], words[2], app.Services.GetRequiredService<TimeProvider>().GetUtcNow()) is not { } span
            || !TryReadSeconds(words.ElementAtOrDefault(3), out var interval))
        {
            return await RefuseAsync(
                $"""
                Usage: {LocationReport} <phone number> <from> <to> [<seconds>]
                   or: {LocationReport} <phone number> last <minutes> [<seconds>]
                A time has its zone, for example 2027-03-01T18:30:00Z. One point is expected in each interval of <seconds>. Without it, the interval is that of a trip.
                """);
        }

        return await RunAsync(app, async services =>
        {
            if (await services.GetRequiredService<IAccountSearch>().FindAsync(AccountKind.Driver, words[0], CancellationToken.None) is not { } driver)
            {
                return await RefuseAsync("No driver has this number.");
            }

            var report = await services.GetRequiredService<ILocationReports>()
                .CreateAsync(driver, span.From, span.To, interval, CancellationToken.None);
            foreach (var line in LocationReportText.Of(report, span.From, span.To))
            {
                await Console.Out.WriteLineAsync(line);
            }

            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when every place of the file is in the table.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command and the file.</param>
    public static async Task<int> AddPlacesAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (WordsOf(arguments) is not [var name])
        {
            return await RefuseAsync(
                $"""
                Usage: {AddPlaces} <file>
                The file is a CSV file in UTF-8. Each line is one place: the Arabic name, the English name or nothing, the latitude, the longitude.
                """);
        }

        byte[] file;
        try
        {
            file = await File.ReadAllBytesAsync(name);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return await RefuseAsync($"The file {name} cannot be read.");
        }

        var places = PlaceFile.Read(file);
        if (places.Problems.Count > 0)
        {
            var more = places.Problems.Count - MostProblems;
            return await RefuseAsync(string.Join('\n', [
                "Nothing was added. The file is wrong:",
                .. places.Problems.Take(MostProblems).Select(problem => "  " + problem),
                .. more > 0 ? [$"  and {more} more"] : Array.Empty<string>()]));
        }

        return await RunAsync(app, async services =>
        {
            var added = await services.GetRequiredService<IPlaces>().AddMissingAsync(Actor.System, places.Places, CancellationToken.None);
            await Console.Out.WriteLineAsync($"New places: {added.Added}. There already: {added.AlreadyThere}.");
            return 0;
        });
    }

    /// <summary>Returns the exit code of the process: 0 when the places are printed.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    public static Task<int> ListPlacesAsync(this WebApplication app) => RunAsync(app, async services =>
    {
        var places = await services.GetRequiredService<IPlaces>().ListAsync(Actor.System, CancellationToken.None);

        // The console of Windows has a page of codes without Arabic letters.
        Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        foreach (var place in places)
        {
            await Console.Out.WriteLineAsync($"{place.Id}\t{place.Point}\t{place.NameArabic}\t{place.NameEnglish}");
        }

        await Console.Out.WriteLineAsync($"Places: {places.Count}");
        return 0;
    });

    /// <summary>Returns the exit code of the process: 0 when the place is gone.</summary>
    /// <param name="app">The host. It does not serve requests.</param>
    /// <param name="arguments">The command line: the command and the identifier that <c>list-places</c> prints.</param>
    public static async Task<int> RemovePlaceAsync(this WebApplication app, IReadOnlyList<string> arguments)
    {
        if (WordsOf(arguments) is not [var word] || !Guid.TryParse(word, out var id))
        {
            return await RefuseAsync($"Usage: {RemovePlace} <identifier>. {ListPlaces} prints the identifiers.");
        }

        return await RunAsync(app, async services =>
        {
            await services.GetRequiredService<IPlaces>().RemoveAsync(Actor.System, id, CancellationToken.None);
            await Console.Out.WriteLineAsync($"The place {id} is removed.");
            return 0;
        });
    }

    private static (DateTimeOffset From, DateTimeOffset To)? SpanOf(string first, string second, DateTimeOffset now)
    {
        if (first == "last")
        {
            return int.TryParse(second, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) && minutes > 0
                ? (now.AddMinutes(-minutes), now)
                : null;
        }

        return TryReadTime(first, out var from) && TryReadTime(second, out var to) && from < to ? (from, to) : null;
    }

    /// <summary>A time without its zone is refused, as everywhere.</summary>
    private static bool TryReadTime(string text, out DateTimeOffset time) => DateTimeOffset.TryParseExact(
        text,
        ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"],
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
        out time);

    private static GeoPoint? ReadPoint(string latitude, string longitude)
    {
        const NumberStyles Decimal = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return double.TryParse(latitude, Decimal, CultureInfo.InvariantCulture, out var lat) && GeoPoint.IsLatitude(lat)
            && double.TryParse(longitude, Decimal, CultureInfo.InvariantCulture, out var lng) && GeoPoint.IsLongitude(lng)
                ? new(lat, lng)
                : null;
    }

    private static bool TryReadSeconds(string? text, out TimeSpan? interval)
    {
        var isNumber = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds > 0;
        interval = isNumber ? TimeSpan.FromSeconds(seconds) : null;
        return isNumber || text is null;
    }

    private static List<string> WordsOf(IReadOnlyList<string> arguments) =>
        [.. arguments.Skip(1).TakeWhile(word => !word.StartsWith("--", StringComparison.Ordinal))];

    private static bool IsNamed(StaffRoleView role, string name) =>
        string.Equals(role.Initial, name, StringComparison.OrdinalIgnoreCase)
        || string.Equals(role.Name.English, name, StringComparison.OrdinalIgnoreCase)
        || role.Name.Arabic == name;

    /// <summary>The address of the server of a developer, or the public address of an environment.</summary>
    private static string AddressOf(WebApplication app) => app.Environment.IsDevelopment()
        ? app.Configuration["urls"]?.Split(';')[0].TrimEnd('/') ?? ""
        : app.Services.GetRequiredService<PublicEntrance>().Text;

    /// <summary>Runs a command, and turns a refusal of a module into a line for the person at the console.</summary>
    private static async Task<int> RunAsync(WebApplication app, Func<IServiceProvider, Task<int>> command)
    {
        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            return await command(scope.ServiceProvider);
        }
        catch (AppException failure)
        {
            var fields = failure.Fields?.SelectMany(field => field.Value.Select(error => $" {field.Key}: {error.Message.English}")) ?? [];
            return await RefuseAsync($"{failure.Error.Title.English}.{string.Concat(fields)}");
        }
#pragma warning disable CA1031 // The process ends here, and the exit code tells the caller.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            LogCommandFailed(app.Logger, failure);
            return 1;
        }
    }

    private static async Task<int> RefuseAsync(string reason)
    {
        await Console.Error.WriteLineAsync(reason);
        return 1;
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "The migration failed")]
    private static partial void LogMigrationFailed(ILogger logger, Exception failure);

    [LoggerMessage(Level = LogLevel.Critical, Message = "The command failed")]
    private static partial void LogCommandFailed(ILogger logger, Exception failure);
}
