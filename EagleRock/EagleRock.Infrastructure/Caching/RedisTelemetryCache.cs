using System.Text.Json;
using EagleRock.Application.Abstractions;
using EagleRock.Domain.Entities;
using StackExchange.Redis;

namespace EagleRock.Infrastructure.Caching;

public sealed class RedisTelemetryCache(IConnectionMultiplexer connectionMultiplexer) : IEagleBotTelemetryCache
{
    private const string BotIdsKey = "eaglebots:ids";
    private readonly IConnectionMultiplexer _connectionMultiplexer = connectionMultiplexer;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public async Task UpsertAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
    {
        var database = _connectionMultiplexer.GetDatabase();
        var key = GetBotKey(telemetry.EagleBotId);
        var payload = JsonSerializer.Serialize(telemetry, _jsonOptions);

        await database.StringSetAsync(key, payload);
        await database.SetAddAsync(BotIdsKey, telemetry.EagleBotId);
    }

    public async Task<IReadOnlyCollection<EagleBotTelemetry>> GetAllAsync(CancellationToken cancellationToken)
    {
        var database = _connectionMultiplexer.GetDatabase();
        var botIds = await database.SetMembersAsync(BotIdsKey);

        if (botIds.Length == 0)
            return [];

        var keys = botIds
            .Select(id => (RedisKey)GetBotKey(id!))
            .ToArray();

        var values = await database.StringGetAsync(keys);

        var results = new List<EagleBotTelemetry>();

        foreach (var value in values)
        {
            if (!value.HasValue) continue;

            var telemetry = JsonSerializer.Deserialize<EagleBotTelemetry>((string)value!, _jsonOptions);
            if (telemetry is not null)
                results.Add(telemetry);
        }

        return results;
    }

    private static string GetBotKey(string botId) => $"eaglebot:{botId}:latest";
}