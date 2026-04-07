using System;
using EagleRock.Domain.Entities;

namespace EagleRock.Application.Abstractions;

public interface ITelemetryEventPublisher
{
    Task PublishAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken);
}
