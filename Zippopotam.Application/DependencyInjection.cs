using Microsoft.Extensions.DependencyInjection;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Services;

namespace Zippopotam.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<PostalCodeService>();
        services.AddScoped<IPostalCodeService>(sp =>
            new CachingPostalCodeService(
                sp.GetRequiredService<IPostalCodeCache>(),
                sp.GetRequiredService<PostalCodeService>()));

        return services;
    }
}
