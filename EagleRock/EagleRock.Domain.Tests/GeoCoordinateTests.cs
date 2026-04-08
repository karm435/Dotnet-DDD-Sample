using System;
using EagleRock.Domain.ValueObjects;
using FluentAssertions;

namespace EagleRock.Domain.Tests;

public class GeoCoordinateTests
{
    [Fact]
    public void Should_Throw_When_Latitude_Out_Of_Range()
    {
        var act = () => new GeoCoordinate(100m, 10m);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Should_Throw_When_Longitude_Out_Of_Range()
    {
        var act = () => new GeoCoordinate(0m, 200m);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(-90, -180)]   // SW corner
    [InlineData(90, 180)]     // NE corner
    [InlineData(0, 0)]        // null island
    [InlineData(-27.4698, 153.0251)] // Brisbane (real-world reference)
    public void Should_Succeed_For_Valid_Coordinates(double lat, double lon)
    {
        var act = () => new GeoCoordinate((decimal)lat, (decimal)lon);
        act.Should().NotThrow();
    }

    [Fact]
    public void Should_Store_Values_Correctly()
    {
        var coord = new GeoCoordinate(-27.4698m, 153.0251m);

        coord.Latitude.Should().Be(-27.4698m);
        coord.Longitude.Should().Be(153.0251m);
    }
}
