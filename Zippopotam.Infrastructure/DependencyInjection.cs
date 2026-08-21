using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Zippopotam.Application.Interfaces;
using Zippopotam.Infrastructure.BackgroundJobs;
using Zippopotam.Infrastructure.Caching;
using Zippopotam.Infrastructure.ExternalApi;
using Zippopotam.Infrastructure.Persistence;

namespace Zippopotam.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Entity Framework / SQL Server
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // Caching
        services.AddMemoryCache(options => options.SizeLimit = 10_000);
        services.AddSingleton<IPostalCodeCache, PostalCodeMemoryCache>();

        // Typed HttpClient for the external Zippopotam provider
        services.AddHttpClient<IPostalCodeProvider, ZippopotamApiClient>(client =>
        {
            var baseUrl = configuration["Zippopotam:BaseUrl"] ?? "https://api.zippopotam.us/";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // Data access
        services.AddScoped<IPostalCodeRepository, PostalCodeRepository>();
        services.AddScoped<IStatsService, StatsService>();

        // Recurring refresh job
        services.AddHostedService<PostalCodeRefreshService>();

        return services;
    }
}
