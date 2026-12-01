using MassTransit;
using MicroserviceStarter.Application.Abstractions.Caching;
using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Infrastructure.Caching;
using MicroserviceStarter.Infrastructure.Database;
using MicroserviceStarter.Infrastructure.Messaging;
using MicroserviceStarter.Infrastructure.Outbox;
using MicroserviceStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MicroserviceStarter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("Database");

        services.AddDbContext<ApplicationDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable("__EFMigrationsHistory", "public"))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        AddCaching(services, configuration);
        AddMessaging(services, configuration);

        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        return services;
    }

    private static void AddCaching(IServiceCollection services, IConfiguration configuration)
    {
        string? redis = configuration.GetConnectionString("Redis");

        if (!string.IsNullOrWhiteSpace(redis))
        {
            services.AddStackExchangeRedisCache(options => options.Configuration = redis);
        }

#pragma warning disable EXTEXP0018 // HybridCache API is stable in .NET 10.
        services.AddHybridCache();
#pragma warning restore EXTEXP0018

        services.AddScoped<ICacheService, HybridCacheService>();
    }

    private static void AddMessaging(IServiceCollection services, IConfiguration configuration)
    {
        string transport = configuration["Messaging:Transport"] ?? "RabbitMQ";

        services.AddMassTransit(bus =>
        {
            bus.AddConsumer<ProductCreatedConsumer>();

            if (transport.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
            {
                bus.UsingInMemory((context, configurator) => configurator.ConfigureEndpoints(context));
            }
            else
            {
                bus.UsingRabbitMq((context, configurator) =>
                {
                    configurator.Host(
                        configuration["Messaging:Host"] ?? "rabbitmq",
                        configuration["Messaging:VirtualHost"] ?? "/",
                        host =>
                        {
                            host.Username(configuration["Messaging:Username"] ?? "guest");
                            host.Password(configuration["Messaging:Password"] ?? "guest");
                        });

                    configurator.ConfigureEndpoints(context);
                });
            }
        });

        // Integration events are staged in the transactional outbox and published
        // in the background by OutboxProcessorBackgroundService.
        services.AddScoped<IEventBus, OutboxEventBus>();
        services.AddHostedService<OutboxProcessorBackgroundService>();
    }
}
