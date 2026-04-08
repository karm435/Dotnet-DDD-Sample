using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace EagleRock.Api.Tests.Endpoints
{
    public class TelemetryEndpointsTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client = factory.CreateClient();

        // ---------------------------------------------------------------------------
        // POST /api/v1/telemetry
        // ---------------------------------------------------------------------------

        [Fact]
        public async Task PostTelemetry_Should_ReturnAccepted()
        {
            var response = await _client.PostAsJsonAsync("/api/v1/telemetry", ValidRequest("bot-happy-path"));

            response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        [Fact]
        public async Task PostTelemetry_Should_ReturnBadRequest_When_EagleBotId_Missing()
        {
            var request = ValidRequestObject() with { eagleBotId = "" };

            var response = await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task PostTelemetry_Should_ReturnBadRequest_When_Longitude_Invalid()
        {
            var request = ValidRequestObject() with { longitude = 200m };

            var response = await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task PostTelemetry_Should_ReturnBadRequest_When_FlowRate_Negative()
        {
            var request = ValidRequestObject() with { trafficFlowRate = -1m };

            var response = await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // ---------------------------------------------------------------------------
        // Concurrency — proves InMemoryTelemetryCache is thread-safe under parallel load
        // ---------------------------------------------------------------------------

        [Fact]
        public async Task PostTelemetry_Concurrent_Requests_Should_All_Return_Accepted()
        {
            // Simulate 20 different bots posting simultaneously — mirrors real-world burst traffic
            // from a fleet of devices. This test would expose races in a non-thread-safe cache.
            var tasks = Enumerable.Range(1, 20)
                .Select(i => _client.PostAsJsonAsync("/api/v1/telemetry", ValidRequest($"concurrent-bot-{i}")));

            var responses = await Task.WhenAll(tasks);

            responses.Should().AllSatisfy(r => r.StatusCode.Should().Be(HttpStatusCode.Accepted));
        }

        // ---------------------------------------------------------------------------
        // GET /api/v1/eaglebots/active
        // ---------------------------------------------------------------------------

        [Fact]
        public async Task GetActiveEagleBots_Should_ReturnPreviouslyIngestedBot()
        {
            // Timestamp is 2 minutes before the FakeClock's fixed time of 2026-04-07T00:00:00Z
            var request = ValidRequestObject() with
            {
                eagleBotId = "bot-recent",
                timestampUtc = "2026-04-06T23:58:00Z"
            };

            await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            var response = await _client.GetAsync("/api/v1/eaglebots/active");
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadAsStringAsync();
            body.Should().Contain("bot-recent");
        }

        [Fact]
        public async Task GetActiveEagleBots_Should_Return_Empty_When_No_Data()
        {
            // Use a dedicated client with a fresh factory so this test is isolated
            await using var isolatedFactory = new CustomWebApplicationFactory();
            var isolatedClient = isolatedFactory.CreateClient();

            var response = await isolatedClient.GetAsync("/api/v1/eaglebots/active");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadAsStringAsync();
            body.Should().Be("[]");
        }

        [Fact]
        public async Task GetActiveEagleBots_Should_Not_Return_Inactive_Bot()
        {
            // Timestamp is 10 minutes old — beyond the 5-minute active window
            var request = ValidRequestObject() with
            {
                eagleBotId = "bot-stale",
                timestampUtc = "2026-04-06T23:50:00Z"
            };

            await _client.PostAsJsonAsync("/api/v1/telemetry", request);

            var response = await _client.GetAsync("/api/v1/eaglebots/active");
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadAsStringAsync();
            body.Should().NotContain("bot-stale");
        }

        // ---------------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------------

        private static object ValidRequest(string botId) => new
        {
            eagleBotId = botId,
            latitude = -27.4698m,
            longitude = 153.0251m,
            timestampUtc = "2026-04-07T00:00:00Z",
            roadName = "Pacific Motorway",
            direction = "Northbound",
            trafficFlowRate = 120.5m,
            averageVehicleSpeed = 78.2m
        };

        // Record allows `with` expressions for single-field overrides in negative tests
        private static RequestOverride ValidRequestObject() => new(
            eagleBotId: "bot-default",
            latitude: -27.4698m,
            longitude: 153.0251m,
            timestampUtc: "2026-04-07T00:00:00Z",
            roadName: "Pacific Motorway",
            direction: "Northbound",
            trafficFlowRate: 120.5m,
            averageVehicleSpeed: 78.2m);

        private record RequestOverride(
            string eagleBotId,
            decimal latitude,
            decimal longitude,
            string timestampUtc,
            string roadName,
            string direction,
            decimal trafficFlowRate,
            decimal averageVehicleSpeed);
    }
}
