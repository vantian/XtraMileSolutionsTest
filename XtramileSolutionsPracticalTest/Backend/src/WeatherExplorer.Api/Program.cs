using WeatherExplorer.Api.Application;
using WeatherExplorer.Api.Infrastructure;
using WeatherExplorer.Api.Infrastructure.Persistence;
using WeatherExplorer.Api.Presentation.Extensions;

// Composition root: registers each layer, creates the in-memory schema, then builds the HTTP pipeline.
// Layer details live in their own DependencyInjection/extension classes to keep this file declarative.
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure()
    .AddPresentation();

var app = builder.Build();

// Opens the keeper connection and creates the schema before the first request (data lives until the process exits).
await app.Services.InitializeDatabaseAsync(app.Lifetime.ApplicationStopping);

app.UsePresentation();

await app.RunAsync();

/// <summary>
/// Entry point type, declared partial so <c>WebApplicationFactory&lt;Program&gt;</c>
/// in the integration tests can reference the top-level-statement host.
/// </summary>
public partial class Program;
