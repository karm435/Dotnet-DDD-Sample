using System;

namespace EagleRock.Application.Dtos;

public sealed record EagleBotStatusDto(
    string EagleBotId, 
    decimal Latitude,
    decimal Longitude,
    string Status, 
    DateTimeOffset TimestampUtc,
    string RoadName,
    string Direction,
    decimal TrafficFlowRate,
    decimal AverageVehicleSpeed);
