using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using XtrailePraticalTest.Application.Abstractions;

namespace XtrailePraticalTest.Application;

public static class DependencyInjection {

    public static IServiceCollection AddApplication(this IServiceCollection services) {
        services.AddMediator(options => {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors = [typeof(ValidationPipelineBehavior<,>)];
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Scoped);
        services.AddSingleton(TimeProvider.System);
        services.AddMemoryCache();

        return services;
    }
}
