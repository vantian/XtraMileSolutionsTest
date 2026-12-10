using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using XtrailePraticalTest.Infrastructure.Persistence.Seeders;

namespace XtrailePraticalTest.Infrastructure.Persistence;

public static class DependencyInjection {

    public static IServiceCollection RegisterServices(this IServiceCollection services, IConfiguration configuration) {

        services.AddMemoryCache();

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

        var countriesNowBaseUrl = configuration["CountriesNow:BaseUrl"]
            ?? throw new InvalidOperationException("'CountriesNow:BaseUrl' is not configured.");
        services.AddHttpClient<CountrySeeder>(client => {
            client.BaseAddress = new Uri(countriesNowBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }
}
