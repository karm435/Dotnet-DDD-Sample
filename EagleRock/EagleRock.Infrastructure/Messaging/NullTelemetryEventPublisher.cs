using EagleRock.Application.Abstractions;
using EagleRock.Domain.Entities;

namespace EagleRock.Infrastructure.Messaging;

// Why do we need this?
public sealed class NullTelemetryEventPublisher : ITelemetryEventPublisher
{
    public Task PublishAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
        => Task.CompletedTask;
}