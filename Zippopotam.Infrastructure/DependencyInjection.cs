using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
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
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddMemoryCache(options => options.SizeLimit = 10_000);
        services.AddSingleton<IPostalCodeCache, PostalCodeMemoryCache>();

        services.AddHttpClient<IPostalCodeProvider, ZippopotamApiClient>(client =>
        {
            var baseUrl = configuration["Zippopotam:BaseUrl"] ?? "https://api.zippopotam.us/";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        }).AddStandardResilienceHandler(options =>
        {

            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(8);
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
            options.Retry.MaxRetryAttempts = 2;
        });

        services.AddScoped<IPostalCodeRepository, PostalCodeRepository>();
        services.AddScoped<IStatsService, StatsService>();

        services.AddHostedService<PostalCodeRefreshService>();

        return services;
    }
}
