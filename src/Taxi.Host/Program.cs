using Taxi.Host;
using Taxi.Host.Errors;
using Taxi.Host.Logs;
using Taxi.Host.OpenApi;
using Taxi.Host.Panel;
using Taxi.Host.Requests;
using Taxi.Persistence;

// Another first word than a command would start the server by mistake.
var command = args is [var first, ..] && !first.StartsWith('-') ? first : null;
if (command is not null && !HostCommands.All.Contains(command))
{
    await Console.Error.WriteLineAsync($"Unknown command. There are: {string.Join(", ", HostCommands.All)}");
    return 2;
}

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddJsonLines();

// The one place that names the clock of the computer (ARCH-10).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPersistence();
builder.Services.AddRequests();
builder.Services.AddDescription();
builder.Services.AddModules(builder.Configuration);

await using var app = builder.Build();
if (command == HostCommands.Migrate)
{
    return await app.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    await app.Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
}

if (command == HostCommands.AddDriver)
{
    return await app.AddDriverAsync(args);
}

if (command == HostCommands.AddStaff)
{
    return await app.AddStaffAsync(args);
}

if (command == HostCommands.SendTestEvent)
{
    return await app.SendTestEventAsync(args);
}

if (command == HostCommands.LocationReport)
{
    return await app.LocationReportAsync(args);
}

if (command == HostCommands.AddPlaces)
{
    return await app.AddPlacesAsync(args);
}

if (command == HostCommands.ListPlaces)
{
    return await app.ListPlacesAsync();
}

if (command == HostCommands.RemovePlace)
{
    return await app.RemovePlaceAsync(args);
}

// From the outside to the inside. Routing has already run, so every step knows the endpoint.
app.UseMiddleware<RequestContextMiddleware>();
app.UseMiddleware<RequestLogMiddleware>();
app.UseMiddleware<PanelHeadersMiddleware>();
app.UseMiddleware<ErrorMiddleware>();
app.UseMiddleware<PanelAccessMiddleware>();
app.UseMiddleware<AppPathMiddleware>();
app.UseMiddleware<CallerMiddleware>();
app.UseMiddleware<FeatureMiddleware>();

app.MapModules();
app.MapHealth();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.RunAsync();
return 0;
