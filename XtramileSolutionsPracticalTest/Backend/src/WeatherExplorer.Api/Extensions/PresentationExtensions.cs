using System.Diagnostics;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using WeatherExplorer.Api.Presentation.Endpoints;
using WeatherExplorer.Api.Presentation.ExceptionHandlers;
using WeatherExplorer.Api.Presentation.Options;

namespace WeatherExplorer.Api.Presentation.Extensions;

/// <summary>Registers and wires the HTTP layer so <c>Program.cs</c> stays a thin composition root.</summary>
public static class PresentationExtensions
{
    private static readonly string[] AllowedMethods = ["GET", "POST"];
    private static readonly string[] AllowedHeaders = ["Content-Type", "Accept"];
    private static readonly string[] ExposedHeaders = ["Location"];

    /// <summary>
    /// Adds ProblemDetails (with trace IDs), the global exception handler, the validated CORS policy, OpenAPI and health checks.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection for chaining.</returns>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Binding failures (malformed JSON, wrong content type) throw in every environment so they get ProblemDetails too.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

        services.AddFrontendCors();
        services.AddOpenApi();
        services.AddHealthChecks(); // liveness only: no database or provider probes, so it never calls the network
        return services;
    }

    /// <summary>
    /// Builds the middleware pipeline. Order matters:
    /// exception handling and status-code pages wrap everything; routing selects the endpoint; CORS runs after routing and
    /// before endpoint execution (and before any future authentication), so preflights are answered and handled error
    /// responses still carry CORS headers. HTTPS redirection is intentionally absent: TLS terminates at the ingress in
    /// production, and a redirect would break plain-HTTP local runs and CORS preflights.
    /// </summary>
    /// <param name="app">The built application.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication UsePresentation(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages(); // ProblemDetails bodies for 404/405 produced by routing
        app.UseRouting();
        app.UseCors(FrontendCorsOptions.PolicyName);

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();               // /openapi/v1.json
            app.MapScalarApiReference();    // /scalar
        }

        app.MapHealthChecks("/health");

        app.MapGroup("/api")
            .MapCountryEndpoints()
            .MapWeatherEndpoints();

        return app;
    }

    /// <summary>
    /// Registers <see cref="FrontendCorsOptions.PolicyName"/> from validated configuration. The policy is built lazily from
    /// <see cref="IOptions{TOptions}"/>, so environment overrides apply, and the origins are validated at startup.
    /// No credentials are allowed (the API uses none) and preflight results are cached by browsers for one hour.
    /// </summary>
    private static void AddFrontendCors(this IServiceCollection services)
    {
        services.AddOptions<FrontendCorsOptions>().BindConfiguration(FrontendCorsOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<FrontendCorsOptions>, FrontendCorsOptionsValidator>();

        services.AddCors();
        services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
            .Configure<IOptions<FrontendCorsOptions>>((cors, frontend) =>
            {
                var origins = frontend.Value.AllowedOrigins
                    .Select(o => FrontendCorsOptions.TryNormalizeOrigin(o, out var normalized) ? normalized : null)
                    .OfType<string>()
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                cors.AddPolicy(FrontendCorsOptions.PolicyName, policy => policy
                    .WithOrigins(origins)
                    .WithMethods(AllowedMethods)
                    .WithHeaders(AllowedHeaders)
                    .WithExposedHeaders(ExposedHeaders)
                    .SetPreflightMaxAge(TimeSpan.FromHours(1)));
            });
    }
}
