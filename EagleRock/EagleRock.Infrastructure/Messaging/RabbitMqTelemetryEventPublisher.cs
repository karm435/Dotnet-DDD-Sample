using System.Text;
using System.Text.Json;
using EagleRock.Application.Abstractions;
using EagleRock.Domain.Entities;
using RabbitMQ.Client;

namespace EagleRock.Infrastructure.Messaging;

// Injects a singleton IConnection — one long-lived TCP connection shared across all publishes.
// Creating a new connection per message (previous approach) causes TCP socket exhaustion and
// high latency under the load of thousands of concurrent devices.
// Channels are cheap (~KB RAM each) so we create one per publish and dispose immediately.
public sealed class RabbitMqTelemetryEventPublisher(IConnection connection) : ITelemetryEventPublisher
{
    private readonly IConnection _connection = connection;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public async Task PublishAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
    {
        using var channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

        // ExchangeDeclare is idempotent — safe to call on every publish; RabbitMQ ignores
        // redundant declarations when the parameters are identical.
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