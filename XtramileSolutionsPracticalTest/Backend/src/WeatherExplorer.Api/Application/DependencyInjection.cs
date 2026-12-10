using FluentValidation;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WeatherExplorer.Api.Application.Common.Behaviors;

namespace WeatherExplorer.Api.Application;

/// <summary>Registers the Application layer: Mediator (source-generated), the validation pipeline, validators and the clock.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds Application services.
    /// Mediator is registered with a <b>scoped</b> lifetime so handlers can depend on scoped Infrastructure services
    /// (DbContext, repositories). <see cref="ValidationBehavior{TMessage,TResponse}"/> is the single pipeline behavior.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Options are read by the Mediator source generator at compile time, so they must stay simple literals.
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        });

        services.AddValidatorsFromAssemblyContaining<ValidationBehavior<Mediator.IMessage, object>>(ServiceLifetime.Scoped, includeInternalTypes: true);
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
