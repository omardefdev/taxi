using Taxi.Host;
using Taxi.Persistence;

// "migrate" is the only command. Another word would start the server by mistake.
var command = args is [var first, ..] && !first.StartsWith('-') ? first : null;
if (command is not (null or HostCommands.Migrate))
{
    await Console.Error.WriteLineAsync($"Unknown command. The only one is: {HostCommands.Migrate}");
    return 2;
}

var builder = WebApplication.CreateBuilder(args);

// The one place that names the clock of the computer (ARCH-10).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPersistence();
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

app.MapModules();
app.MapHealth();

await app.RunAsync();
return 0;
