using System.Text;
using System.Text.Json;
using EagleRock.Application.Abstractions;
using EagleRock.Domain.Entities;
using RabbitMQ.Client;

namespace EagleRock.Infrastructure.Messaging;

public sealed class RabbitMqTelemetryEventPublisher(IConnectionFactory connectionFactory) : ITelemetryEventPublisher
{
    private readonly IConnectionFactory _connectionFactory = connectionFactory;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public async Task PublishAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync(cancellationToken);
        using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: "eaglerock.telemetry",
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(telemetry, _jsonOptions));

        await channel.BasicPublishAsync(
            exchange: "eaglerock.telemetry",
            routingKey: "telemetry.received",
            mandatory: false,
            body: body,
            cancellationToken: cancellationToken);
    }
}