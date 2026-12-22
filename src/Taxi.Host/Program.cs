using Taxi.Host;
using Taxi.Host.Errors;
using Taxi.Host.Logs;
using Taxi.Host.OpenApi;
using Taxi.Host.Requests;
using Taxi.Persistence;

// "migrate" is the only command. Another word would start the server by mistake.
var command = args is [var first, ..] && !first.StartsWith('-') ? first : null;
if (command is not (null or HostCommands.Migrate))
{
    await Console.Error.WriteLineAsync($"Unknown command. The only one is: {HostCommands.Migrate}");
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

// From the outside to the inside. Routing has already run, so every step knows the endpoint.
app.UseMiddleware<RequestContextMiddleware>();
app.UseMiddleware<RequestLogMiddleware>();
app.UseMiddleware<ErrorMiddleware>();
app.UseMiddleware<AppPathMiddleware>();
app.UseMiddleware<FeatureMiddleware>();

app.MapModules();
app.MapHealth();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.RunAsync();
return 0;
