using ChefExpress.Application.Auth;
using ChefExpress.Application.Professionals;

using Microsoft.Extensions.DependencyInjection;

namespace ChefExpress.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Use-case services (one per module)
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileLocationService, ProfileLocationService>();
        return services;
    }
}
