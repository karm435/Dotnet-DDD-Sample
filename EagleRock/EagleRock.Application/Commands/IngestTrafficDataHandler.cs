using EagleRock.Application.Abstractions;
using EagleRock.Domain.Entities;
using EagleRock.Domain.Enums;
using EagleRock.Domain.ValueObjects;

namespace EagleRock.Application.Commands;

public sealed class IngestTrafficDataHandler(
    IEagleBotTelemetryCache cache,
    ITelemetryEventPublisher publisher)
{
    private readonly IEagleBotTelemetryCache _cache = cache;
    private readonly ITelemetryEventPublisher _publisher = publisher;

    public async Task HandleAsync(IngestTrafficDataCommand command, CancellationToken ct)
    {
        var telemetry = new EagleBotTelemetry(
            command.EagleBotId,
            new GeoCoordinate(command.Latitude, command.Longitude),
            command.TimestampUtc,
            command.RoadName,
            ParseDirection(command.Direction),
            command.TrafficFlowRate,
            command.AverageVehicleSpeed);

        await _cache.UpsertAsync(telemetry, ct);
        await _publisher.PublishAsync(telemetry, ct);
    }

    private static TrafficDirection ParseDirection(string direction)
        => Enum.TryParse<TrafficDirection>(direction, true, out var parsed)
            ? parsed
            : TrafficDirection.Unknown;
}