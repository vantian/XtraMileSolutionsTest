using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using WeatherExplorer.Api.Application;
using WeatherExplorer.Api.Application.Common.Behaviors;
using WeatherExplorer.Api.Application.Modules.Cities.Queries;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Services;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;

namespace WeatherExplorer.UnitTests.Application;

/// <summary>
/// Verifies the real source-generated Mediator wiring from <see cref="DependencyInjection.AddApplication"/>:
/// every handler is resolvable, and <see cref="ValidationBehavior{TMessage,TResponse}"/> runs before handlers.
/// Infrastructure services are substituted, so nothing leaves the process.
/// </summary>
public sealed class MediatorPipelineTests : IDisposable
{
    private readonly ICountryService _countryService = TestData.CountryService();
    private readonly ServiceProvider _provider;

    /// <summary>Builds the container with scope and build-time validation, as the Development host does.</summary>
    public MediatorPipelineTests()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddScoped(_ => _countryService);
        services.AddScoped(_ => Substitute.For<IWeatherService>());
        services.AddScoped(_ => Substitute.For<IWeatherNoteRepository>());
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>Invalid input is rejected by the pipeline before the handler, so the provider is never called.</summary>
    [Fact]
    public async Task Send_InvalidQuery_ThrowsValidationBeforeHandler()
    {
        // Arrange
        await using var scope = _provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => mediator.Send(new GetCitiesQuery("INVALID"), TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.Contains(exception.Errors, e => e.PropertyName == nameof(GetCitiesQuery.CountryCode));
        await _countryService.DidNotReceive().GetCitiesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Valid input flows through the behavior to the handler and back.</summary>
    [Fact]
    public async Task Send_ValidQuery_ReachesHandler()
    {
        // Arrange
        await using var scope = _provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Act
        var cities = await mediator.Send(new GetCitiesQuery("id"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Bogor", "Jakarta"], cities.Select(c => c.Name));
    }

    /// <summary>The behavior aggregates failures from every validator and skips <c>next</c> when any fail.</summary>
    [Fact]
    public async Task ValidationBehavior_MultipleValidators_AggregatesAndShortCircuits()
    {
        // Arrange
        var first = new InlineValidator<GetCitiesQuery>();
        first.RuleFor(q => q.CountryCode).Must(_ => false).WithMessage("first");
        var second = new InlineValidator<GetCitiesQuery>();
        second.RuleFor(q => q.CountryCode).Must(_ => false).WithMessage("second");
        var behavior = new ValidationBehavior<GetCitiesQuery, IReadOnlyList<WeatherExplorer.Api.Application.Modules.Cities.Dtos.CityDto>>([first, second]);
        var nextCalled = false;

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => behavior.Handle(
            new GetCitiesQuery("ID"),
            (_, _) =>
            {
                nextCalled = true;
                return ValueTask.FromResult<IReadOnlyList<WeatherExplorer.Api.Application.Modules.Cities.Dtos.CityDto>>([]);
            },
            TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.False(nextCalled);
        Assert.Equal(["first", "second"], exception.Errors.Select(e => e.ErrorMessage));
    }

    /// <inheritdoc />
    public void Dispose() => _provider.Dispose();
}
