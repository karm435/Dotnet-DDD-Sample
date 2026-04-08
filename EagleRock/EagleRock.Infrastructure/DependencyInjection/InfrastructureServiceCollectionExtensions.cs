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
            // Register a single long-lived IConnection (one TCP connection for the entire app lifetime).
            // This is the RabbitMQ-recommended pattern for high-throughput producers: share one
            // connection, open a new cheap channel per operation, then close the channel.
            services.AddSingleton<IConnection>(_ =>
            {
                var factory = new ConnectionFactory
                {
                    HostName = configuration["RabbitMq:HostName"] ?? "localhost",
                    Port = configuration.GetValue<int>("RabbitMq:Port", 5672),
                    UserName = configuration["RabbitMq:UserName"] ?? "guest",
                    Password = configuration["RabbitMq:Password"] ?? "guest",
                    VirtualHost = configuration["RabbitMq:VirtualHost"] ?? "/"
                };
                return factory.CreateConnectionAsync().GetAwaiter().GetResult();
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