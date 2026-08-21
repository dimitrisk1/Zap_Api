using Microsoft.Extensions.DependencyInjection;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Services;

namespace Zippopotam.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPostalCodeService, PostalCodeService>();

        return services;
    }
}
