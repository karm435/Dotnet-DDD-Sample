using System;

namespace EagleRock.Application.Dtos;

public sealed record EagleBotStatusDto(
    string EagleBotId, //TODO: Should we return this id?
    decimal Latitude,
    decimal Longitude,
    string Status, // why string and not enum?
    DateTimeOffset TimestampUtc,
    string RoadName,
    string Direction,
    decimal TrafficFlowRate,
    decimal AverageVehicleSpeed);
