using EagleRock.Application.Abstractions;
using EagleRock.Application.Commands;
using EagleRock.Domain.Entities;
using EagleRock.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace EagleRock.Application.Tests;

public class IngestTrafficDataHandlerTests
{
    private static readonly DateTimeOffset Timestamp = new(2026, 4, 7, 0, 0, 0, TimeSpan.Zero);

    private static IngestTrafficDataCommand ValidCommand(
        string botId = "bot-1",
        string direction = "Northbound") =>
        new(botId, -27.4698m, 153.0251m, Timestamp, "Pacific Motorway", direction, 120.5m, 78.3m);

    [Fact]
    public async Task Should_Upsert_To_Cache_And_Publish_Event()
    {
        var (sut, cache, publisher) = Build();

        await sut.HandleAsync(ValidCommand(), CancellationToken.None);

        await cache.Received(1).UpsertAsync(Arg.Any<EagleBotTelemetry>(), Arg.Any<CancellationToken>());
        await publisher.Received(1).PublishAsync(Arg.Any<EagleBotTelemetry>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("Northbound", TrafficDirection.Northbound)]
    [InlineData("northbound", TrafficDirection.Northbound)]
    [InlineData("Southbound", TrafficDirection.Southbound)]
    [InlineData("Eastbound", TrafficDirection.Eastbound)]
    [InlineData("Westbound", TrafficDirection.Westbound)]
    [InlineData("Unknown", TrafficDirection.Unknown)]
    public async Task Should_Map_Direction_String_To_Enum(
        string directionInput, TrafficDirection expected)
    {
        var (sut, cache, _) = Build();
        EagleBotTelemetry? stored = null;
        await cache.UpsertAsync(Arg.Do<EagleBotTelemetry>(t => stored = t), Arg.Any<CancellationToken>());

        await sut.HandleAsync(ValidCommand(direction: directionInput), CancellationToken.None);

        stored!.Direction.Should().Be(expected);
    }

    [Fact]
    public async Task Should_Default_To_Unknown_For_Unrecognised_Direction()
    {
        var (sut, cache, _) = Build();
        EagleBotTelemetry? stored = null;
        await cache.UpsertAsync(Arg.Do<EagleBotTelemetry>(t => stored = t), Arg.Any<CancellationToken>());

        await sut.HandleAsync(ValidCommand(direction: "GARBAGE"), CancellationToken.None);

        stored!.Direction.Should().Be(TrafficDirection.Unknown);
    }

    [Fact]
    public async Task Should_Throw_When_EagleBotId_Is_Empty()
    {
        var (sut, _, _) = Build();
        var command = ValidCommand(botId: "");

        var act = () => sut.HandleAsync(command, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private static (IngestTrafficDataHandler sut, IEagleBotTelemetryCache cache, ITelemetryEventPublisher publisher) Build()
    {
        var cache = Substitute.For<IEagleBotTelemetryCache>();
        var publisher = Substitute.For<ITelemetryEventPublisher>();
        return (new IngestTrafficDataHandler(cache, publisher), cache, publisher);
    }
}
