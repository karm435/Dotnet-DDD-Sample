using System;

namespace EagleRock.Application.Abstractions;

public interface ISystemClock
{
    DateTimeOffset UtcNow { get; }
}
