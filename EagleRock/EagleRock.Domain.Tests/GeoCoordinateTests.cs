using System;
using EagleRock.Domain.ValueObjects;
using FluentAssertions;

namespace EagleRock.Domain.Tests;

public class GeoCoordinateTests
{
    [Fact]
    public void Constructor_Should_Throw_When_Latitude_Out_Of_Range()
    {
        var act = () => new GeoCoordinate(100, 10);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
