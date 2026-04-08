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

    // TTL is deliberately longer than the 5-min active window so data is still readable
    // during the brief grace period after a bot goes silent, and stale data is auto-evicted.
    private const int TtlSeconds = 600;

    // Atomically stores the telemetry JSON and registers the bot ID in a single Redis round-trip.
    // Without this Lua script, two separate commands create a race window: a concurrent GET
    // could miss the new bot, or a crash between the two writes would orphan the key forever.
    private static readonly LuaScript UpsertScript = LuaScript.Prepare("""
        redis.call('SET', @botKey, @payload, 'EX', @ttl)
        redis.call('SADD', @idsKey, @botId)
        return 1
        """);

    public async Task UpsertAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
    {
        var database = _connectionMultiplexer.GetDatabase();
        var payload = JsonSerializer.Serialize(telemetry, _jsonOptions);

        await database.ScriptEvaluateAsync(UpsertScript, new
        {
            botKey = (RedisKey)GetBotKey(telemetry.EagleBotId),
            payload = (RedisValue)payload,
            ttl = (RedisValue)TtlSeconds,
            idsKey = (RedisKey)BotIdsKey,
            botId = (RedisValue)telemetry.EagleBotId
        });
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