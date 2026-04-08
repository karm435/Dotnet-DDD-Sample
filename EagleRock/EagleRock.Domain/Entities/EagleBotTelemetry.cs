using System;
using System.Text.Json.Serialization;
using EagleRock.Domain.Enums;
using EagleRock.Domain.ValueObjects;

namespace EagleRock.Domain.Entities;

public sealed class EagleBotTelemetry
{
    public string EagleBotId { get; private set; }
    public GeoCoordinate Location { get; }
    public DateTimeOffset TimestampUtc { get; }
    public string RoadName { get; }
    public TrafficDirection Direction { get; }
    public decimal TrafficFlowRate { get; }
    public decimal AverageVehicleSpeed { get; }

    // [JsonConstructor] makes the deserialization contract explicit. Without it, STJ silently
    // infers which constructor to use — if the signature ever changes, deserialization fails
    // at runtime with no compile-time warning.
    [JsonConstructor]
    public EagleBotTelemetry(
        string eagleBotId,
        GeoCoordinate location,
        DateTimeOffset timestampUtc,
        string roadName,
        TrafficDirection direction,
        decimal trafficFlowRate,
        decimal averageVehicleSpeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eagleBotId);
        ArgumentException.ThrowIfNullOrWhiteSpace(roadName);
        ArgumentOutOfRangeException.ThrowIfNegative(trafficFlowRate);
        ArgumentOutOfRangeException.ThrowIfNegative(averageVehicleSpeed);

        EagleBotId = eagleBotId;
        Location = location;
        TimestampUtc = timestampUtc;
        RoadName = roadName;
        Direction = direction;
        TrafficFlowRate = trafficFlowRate;
        AverageVehicleSpeed = averageVehicleSpeed;
    }
}
