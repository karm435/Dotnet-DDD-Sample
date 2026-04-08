using System;

namespace EagleRock.Application.Commands;

public sealed record IngestTrafficDataCommand(
    string EagleBotId,
    decimal Latitude,
    decimal Longitude,
    DateTimeOffset TimestampUtc,
    string RoadName,
    string Direction,
    decimal TrafficFlowRate,
    decimal AverageVehicleSpeed);
