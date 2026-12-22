using Taxi.Host;

var builder = WebApplication.CreateBuilder(args);

// The one place that names the clock of the computer (ARCH-10).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddModules(builder.Configuration);

var app = builder.Build();
app.MapModules();
app.MapGet("/health", () => TypedResults.Ok(HealthResponse.Ok));

app.Run();
