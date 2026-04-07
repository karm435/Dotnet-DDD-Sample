using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace EagleRock.Api.Tests.Endpoints
{
    public class TelemetryEndpointsTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client = factory.CreateClient();

        [Fact]
        public async Task PostTelemetry_Should_ReturnAccepted()
        {
            var request = new
            {
                eagleBotId = "bot-1",
                latitude = -27.4698m,
                longitude = 153.0251m,
                timestampUtc = "2026-04-07T00:00:00Z",
                roadName = "Pacific Motorway",
                direction = "Northbound",
                trafficFlowRate = 120.5m,
                averageVehicleSpeed = 78.2m
            };

            var response = await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        [Fact]
        public async Task GetActiveEagleBots_Should_ReturnPreviouslyIngestedBot()
        {
            var request = new
            {
                eagleBotId = "bot-1",
                latitude = -27.4698m,
                longitude = 153.0251m,
                timestampUtc = "2026-04-06T23:58:00Z",
                roadName = "Pacific Motorway",
                direction = "Northbound",
                trafficFlowRate = 120.5m,
                averageVehicleSpeed = 78.2m
            };

            await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            var response = await _client.GetAsync("/api/v1/eaglebots/active");
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadAsStringAsync();
            body.Should().Contain("bot-1");
        }

        [Fact]
        public async Task PostTelemetry_Should_ReturnBadRequest_When_EagleBotId_Missing()
        {
            var request = new
            {
                eagleBotId = "",
                latitude = -27.4698m,
                longitude = 153.0251m,
                timestampUtc = "2026-04-07T00:00:00Z",
                roadName = "Pacific Motorway",
                direction = "Northbound",
                trafficFlowRate = 120.5m,
                averageVehicleSpeed = 78.2m
            };

            var response = await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }
}