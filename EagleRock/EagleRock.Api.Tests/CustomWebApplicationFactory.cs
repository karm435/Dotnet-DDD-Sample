using System.Collections.Concurrent;
using EagleRock.Application.Abstractions;
using EagleRock.Domain.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EagleRock.Api.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IEagleBotTelemetryCache, InMemoryTelemetryCache>();
            services.AddSingleton<ITelemetryEventPublisher, FakeTelemetryEventPublisher>();
            services.AddSingleton<ISystemClock>(new FakeClock(
                new DateTimeOffset(2026, 4, 7, 0, 0, 0, TimeSpan.Zero)));
        });
    }
}

// ConcurrentDictionary replaces Dictionary to make concurrent integration tests safe.
// Dictionary is not thread-safe: simultaneous POSTs from concurrent test requests would
// race on the internal resize/write operations, causing exceptions or silent data corruption.
internal sealed class InMemoryTelemetryCache : IEagleBotTelemetryCache
{
    private readonly ConcurrentDictionary<string, EagleBotTelemetry> _store = new();

    public Task UpsertAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
    {
        _store[telemetry.EagleBotId] = telemetry;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<EagleBotTelemetry>> GetAllAsync(CancellationToken cancellationToken)
        => Task.FromResult((IReadOnlyCollection<EagleBotTelemetry>)_store.Values.ToArray());
}

internal sealed class FakeTelemetryEventPublisher : ITelemetryEventPublisher
{
    public Task PublishAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

internal sealed class FakeClock(DateTimeOffset utcNow) : ISystemClock
{
    public DateTimeOffset UtcNow { get; } = utcNow;
}