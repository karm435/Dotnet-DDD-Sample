using EagleRock.Application.Abstractions;
using EagleRock.Application.Dtos;
using EagleRock.Domain.Rules;

namespace EagleRock.Application.Queries
{
    public sealed class GetActiveEagleBotsHandler
    {
        private readonly IEagleBotTelemetryCache _cache;
        private readonly ISystemClock _clock;

        public GetActiveEagleBotsHandler(
            IEagleBotTelemetryCache cache,
            ISystemClock clock)
        {
            _cache = cache;
            _clock = clock;
        }

        public async Task<IReadOnlyCollection<EagleBotStatusDto>> HandleAsync(CancellationToken ct)
        {
            var all = await _cache.GetAllAsync(ct);

            return all
                .Where(x => EagleBotActivityRule.IsActive(x, _clock.UtcNow))
                .OrderBy(x => x.EagleBotId)
                .Select(x => new EagleBotStatusDto(
                    x.EagleBotId,
                    x.Location.Latitude,
                    x.Location.Longitude,
                    "Active",
                    x.TimestampUtc,
                    x.RoadName,
                    x.Direction.ToString(),
                    x.TrafficFlowRate,
                    x.AverageVehicleSpeed))
                .ToArray();
        }
    }
}