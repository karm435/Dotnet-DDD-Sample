using EagleRock.Domain.Entities;

namespace EagleRock.Domain.Rules;

public static class EagleBotActivityRule
{
    private static readonly TimeSpan ActiveThreshold = TimeSpan.FromMinutes(5);

    public static bool IsActive(EagleBotTelemetry telemetry, DateTimeOffset nowUtc)
        => nowUtc - telemetry.TimestampUtc <= ActiveThreshold;
}