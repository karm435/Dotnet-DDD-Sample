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
    [Fact]
    public async Task HandleAsync_Should_Return_Only_Active_Bots()
    {
        var cache = Substitute.For<IEagleBotTelemetryCache>();
        var clock = Substitute.For<ISystemClock>();

        var now = new DateTimeOffset(2026, 4, 7, 0, 0, 0, TimeSpan.Zero);
        clock.UtcNow.Returns(now);

        cache.GetAllAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new EagleBotTelemetry(
                "bot-1",
                new GeoCoordinate(-27.4698m, 153.0251m),
                now.AddMinutes(-2),
                "Pacific Motorway",
                TrafficDirection.Northbound,
                120.5m,
                78.3m),

            new EagleBotTelemetry(
                "bot-2",
                new GeoCoordinate(-27.4700m, 153.0300m),
                now.AddMinutes(-10),
                "Gateway Motorway",
                TrafficDirection.Southbound,
                98.0m,
                64.1m)
        ]);

        var sut = new GetActiveEagleBotsHandler(cache, clock);

        var result = await sut.HandleAsync(CancellationToken.None);

        result.Should().HaveCount(1);
        result.Single().EagleBotId.Should().Be("bot-1");
    }
}
