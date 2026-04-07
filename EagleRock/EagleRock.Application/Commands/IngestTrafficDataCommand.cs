using System;

namespace EagleRock.Application.Commands;
//TODO: Command and dto are same shall we use object?
public sealed record IngestTrafficDataCommand(
    string EagleBotId,
    decimal Latitude,
    decimal Longitude,
    DateTimeOffset TimestampUtc, // Why using Utc?
    string RoadName,
    string Direction,
    decimal TrafficFlowRate,
    decimal AverageVehicleSpeed);
