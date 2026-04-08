using EagleRock.Application.Abstractions;
using EagleRock.Application.Queries;
using EagleRock.Domain.Entities;
using EagleRock.Domain.Enums;
using EagleRock.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;

namespace EagleRock.Application.Tests;

public class GetActiveEagleBotsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 4, 7, 0, 0, 0, TimeSpan.Zero);
    private static readonly GeoCoordinate Location = new(-27.4698m, 153.0251m);

    private static EagleBotTelemetry MakeTelemetry(string id, DateTimeOffset timestamp) =>
        new(id, Location, timestamp, "Pacific Motorway", TrafficDirection.Northbound, 100m, 60m);

    [Fact]
    public async Task Should_Return_Only_Active_Bots()
    {
        var (sut, cache, clock) = Build();
        clock.UtcNow.Returns(Now);
        cache.GetAllAsync(Arg.Any<CancellationToken>()).Returns(
        [
            MakeTelemetry("bot-1", Now.AddMinutes(-2)),   // active
            MakeTelemetry("bot-2", Now.AddMinutes(-10))   // inactive — beyond 5-min window
        ]);

        var result = await sut.HandleAsync(CancellationToken.None);

        result.Should().HaveCount(1);
        result.Single().EagleBotId.Should().Be("bot-1");
    }

    [Fact]
    public async Task Should_Return_Empty_When_Cache_Is_Empty()
    {
        var (sut, cache, clock) = Build();
        clock.UtcNow.Returns(Now);
        cache.GetAllAsync(Arg.Any<CancellationToken>()).Returns([]);

        var result = await sut.HandleAsync(CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_Return_Empty_When_All_Bots_Inactive()
    {
        var (sut, cache, clock) = Build();
        clock.UtcNow.Returns(Now);
        cache.GetAllAsync(Arg.Any<CancellationToken>()).Returns(
        [
            MakeTelemetry("bot-1", Now.AddMinutes(-6)),
            MakeTelemetry("bot-2", Now.AddMinutes(-60))
        ]);

        var result = await sut.HandleAsync(CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_Map_Telemetry_Fields_To_Dto()
    {
        var (sut, cache, clock) = Build();
        clock.UtcNow.Returns(Now);
        var timestamp = Now.AddMinutes(-1);
        cache.GetAllAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new EagleBotTelemetry(
                "bot-dto",
                new GeoCoordinate(-27.4698m, 153.0251m),
                timestamp,
                "Gateway Motorway",
                TrafficDirection.Southbound,
                98.5m,
                64.0m)
        ]);

        var result = await sut.HandleAsync(CancellationToken.None);

        var dto = result.Single();
        dto.EagleBotId.Should().Be("bot-dto");
        dto.Latitude.Should().Be(-27.4698m);
        dto.Longitude.Should().Be(153.0251m);
        dto.Status.Should().Be("Active");
        dto.TimestampUtc.Should().Be(timestamp);
        dto.RoadName.Should().Be("Gateway Motorway");
        dto.Direction.Should().Be("Southbound");
        dto.TrafficFlowRate.Should().Be(98.5m);
        dto.AverageVehicleSpeed.Should().Be(64.0m);
    }

    private static (GetActiveEagleBotsHandler sut, IEagleBotTelemetryCache cache, ISystemClock clock) Build()
    {
        var cache = Substitute.For<IEagleBotTelemetryCache>();
        var clock = Substitute.For<ISystemClock>();
        return (new GetActiveEagleBotsHandler(cache, clock), cache, clock);
    }
}
