using System;
using EagleRock.Domain.Entities;

namespace EagleRock.Application.Abstractions;

public interface IEagleBotTelemetryCache
{
    Task UpsertAsync(EagleBotTelemetry telemetry, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<EagleBotTelemetry>> GetAllAsync(CancellationToken cancellationToken);
}
