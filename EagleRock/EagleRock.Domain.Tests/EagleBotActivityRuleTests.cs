using EagleRock.Domain.Entities;
using EagleRock.Domain.Enums;
using EagleRock.Domain.Rules;
using EagleRock.Domain.ValueObjects;
using FluentAssertions;

namespace EagleRock.Domain.Tests;

public class EagleBotActivityRuleTests
{
    private static readonly DateTimeOffset Now = new(2026, 4, 7, 0, 0, 0, TimeSpan.Zero);
    private static readonly GeoCoordinate Location = new(-27.4698m, 153.0251m);

    private static EagleBotTelemetry MakeTelemetry(DateTimeOffset timestamp) =>
        new("bot-1", Location, timestamp, "Pacific Motorway", TrafficDirection.Northbound, 100m, 60m);

    [Fact]
    public void Should_Return_True_When_Within_5_Minutes()
    {
        var telemetry = MakeTelemetry(Now.AddMinutes(-2));

        EagleBotActivityRule.IsActive(telemetry, Now).Should().BeTrue();
    }

    [Fact]
    public void Should_Return_False_When_Beyond_5_Minutes()
    {
        var telemetry = MakeTelemetry(Now.AddMinutes(-6));

        EagleBotActivityRule.IsActive(telemetry, Now).Should().BeFalse();
    }

    [Fact]
    public void Should_Return_True_At_Exact_5_Minute_Boundary()
    {
        // The rule uses <=, so a bot that reported exactly 5 minutes ago is still considered active.
        var telemetry = MakeTelemetry(Now.AddMinutes(-5));

        EagleBotActivityRule.IsActive(telemetry, Now).Should().BeTrue();
    }
}
