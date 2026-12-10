using XtrailePraticalTest.Api.Endpoints;
using XtrailePraticalTest.Api.ExceptionHandlers;
using XtrailePraticalTest.Application;
using XtrailePraticalTest.Infrastructure;
using XtrailePraticalTest.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<UpstreamExceptionHandler>();
builder.Services.AddApplication();
builder.Services.RegisterServices(builder.Configuration);

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.MapCountryApi();
app.MapWeatherApi();
app.MapWeatherNoteApi();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();

public partial class Program;
