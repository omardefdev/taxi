using Taxi.Host;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddModules(builder.Configuration);

var app = builder.Build();
app.MapModules();
app.MapGet("/health", () => TypedResults.Ok(HealthResponse.Ok));

app.Run();
