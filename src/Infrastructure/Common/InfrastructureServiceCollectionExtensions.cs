using System.Reflection;
using CarStop.Application.Common.Interfaces;
using CarStop.Domain.Common;
using CarStop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace CarStop.Infrastructure.Common;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddCarStopInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        params Assembly[] additionalModuleAssemblies)
    {
        var mysqlConnectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? "Server=localhost;Port=3306;Database=carstop_db;User=carstop;Password=carstop_pwd;";

        services.AddDbContext<CarStopDbContext>(options =>
            options.UseMySql(mysqlConnectionString, CarStopDbContext.ServerVersion));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        var redisConnectionString = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnectionString))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var redisOptions = ConfigurationOptions.Parse(redisConnectionString);
                redisOptions.AbortOnConnectFail = false;
                redisOptions.ConnectRetry = 2;
                redisOptions.ConnectTimeout = 2000;
                return ConnectionMultiplexer.Connect(redisOptions);
            });
        }

        services.AddSingleton<ICacheService, RedisCacheService>();

        // Default foundation cross-module implementations (overridable by Wave 1-3 IModuleInstaller registrations)
        services.AddScoped<IEmailService, LoggingEmailService>();
        services.AddSingleton<IImageStorageService, InMemoryImageStorageService>();
        services.AddScoped<IParkingAvailabilityCache, CacheBackedParkingAvailabilityCache>();
        services.AddSingleton<IPaymentNotificationHub, LoggingPaymentNotificationHub>();

        // Scan and execute all IModuleInstaller implementations in Infrastructure (and any extra assemblies)
        services.InstallModulesFromAssemblies(configuration, additionalModuleAssemblies);

        return services;
    }
}
