using EagleRock.Application.Abstractions;
using EagleRock.Infrastructure.Caching;
using EagleRock.Infrastructure.Messaging;
using EagleRock.Infrastructure.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using StackExchange.Redis;

namespace EagleRock.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConnection = configuration.GetConnectionString("Redis")
                              ?? "localhost:6379";

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(redisConnection));

        services.AddSingleton<IEagleBotTelemetryCache, RedisTelemetryCache>();
        services.AddSingleton<ISystemClock, SystemClock>();

        var rabbitEnabled = configuration.GetValue<bool>("RabbitMq:Enabled");

        if (rabbitEnabled)
        {
            services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory
            {
                HostName = configuration["RabbitMq:HostName"] ?? "localhost"
            });

            services.AddSingleton<ITelemetryEventPublisher, RabbitMqTelemetryEventPublisher>();
        }
        else
        {
            services.AddSingleton<ITelemetryEventPublisher, NullTelemetryEventPublisher>();
        }

        return services;
    }
}