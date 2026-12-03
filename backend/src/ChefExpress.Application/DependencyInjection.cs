using ChefExpress.Application.Auth;
using ChefExpress.Application.Orders;
using ChefExpress.Application.Professionals;
using ChefExpress.Application.Professionals.MyAgenda;
using ChefExpress.Application.Professionals.MyProfile;
using ChefExpress.Application.Professionals.Search;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ChefExpress.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Use-case services (one per module)
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileLocationService, ProfileLocationService>();
        services.AddScoped<IProfessionalSearchService, ProfessionalSearchService>();
        services.AddScoped<IMyProfileService, MyProfileService>();
        services.AddScoped<IMyAgendaService, MyAgendaService>();
        services.AddScoped<IOrderService, OrderService>();

        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
