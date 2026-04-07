using System;

namespace EagleRock.Api.Contracts;

public sealed record IngestTrafficDataRequest(
    string EagleBotId,
    decimal Latitude,
    decimal Longitude,
    DateTimeOffset TimestampUtc,
    string RoadName,
    string Direction,
    decimal TrafficFlowRate,
    decimal AverageVehicleSpeed);
