using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Infrastructure.Authentication;
using ChefExpress.Infrastructure.Geocoding;
using ChefExpress.Infrastructure.Orders;
using ChefExpress.Infrastructure.Persistence;
using ChefExpress.Infrastructure.Persistence.Repositories;
using ChefExpress.Infrastructure.Persistence.Seeding;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChefExpress.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var dbOptions = services.AddSettings<DatabaseOptions>(configuration, DatabaseOptions.SectionName);

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Default' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseMySql(
                connectionString,
                new MariaDbServerVersion(Version.Parse(dbOptions.MariaDbVersion)),
                mysql => mysql.EnableRetryOnFailure(maxRetryCount: 5)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        // Repositories (one per module)
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IProfessionalSearchRepository, ProfessionalSearchRepository>();
        services.AddScoped<IProfessionalProfileRepository, ProfessionalProfileRepository>();
        services.AddScoped<DevDataSeeder>();

        // Authentication adapters
        services.AddSettings<JwtOptions>(configuration, JwtOptions.SectionName).EnsureValid(environment.IsDevelopment());
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        services.AddGeocoding(configuration);

        // Service fee (tasks 13 and 15): the rule is built once, and an invalid configuration stops the start.
        services.AddSingleton(services.AddSettings<ServiceFeeOptions>(configuration, ServiceFeeOptions.SectionName).ToRule());
        services.AddScoped<IOrderRepository, OrderRepository>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

        return services;
    }

    /// <summary>
    /// Binds a configuration section once, registers it as <see cref="IOptions{TOptions}"/> and returns it,
    /// so startup code can validate or read it right away.
    /// </summary>
    internal static T AddSettings<T>(this IServiceCollection services, IConfiguration configuration, string sectionName)
        where T : class, new()
    {
        var settings = configuration.GetSection(sectionName).Get<T>() ?? new T();
        services.AddSingleton(Options.Create(settings));
        return settings;
    }

    /// <summary>Applies pending migrations if <c>Database:ApplyMigrationsOnStartup</c> is true.</summary>
    public static async Task ApplyMigrationsIfEnabledAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.ApplyMigrationsOnStartup)
            return;

        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DependencyInjection));
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        logger.LogInformation("Applying database migrations...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database is up to date.");
    }

    /// <summary>
    /// Inserts the development test accounts if <c>Database:SeedDevelopmentData</c> is true.
    /// Call it only in the Development environment (see Program.cs).
    /// </summary>
    public static async Task SeedDevelopmentDataIfEnabledAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (options.SeedDevelopmentData)
            await scope.ServiceProvider.GetRequiredService<DevDataSeeder>().SeedAsync();
    }
}
