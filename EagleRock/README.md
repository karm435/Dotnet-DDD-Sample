# EagleRock Service

Back-end service for the EagleRock traffic-monitoring platform. Receives real-time telemetry from a fleet of **EagleBot** drones, caches the latest state per device in Redis, and streams every ingestion event to a RabbitMQ topic for downstream consumers.

---

## Architecture

```mermaid
flowchart TD
    subgraph Devices["EagleBot Fleet (thousands of drones)"]
        EB1["EagleBot #1"]
        EB2["EagleBot #2"]
        EBN["EagleBot #N"]
    end

    subgraph API["EagleRock Service (.NET 10)"]
        direction TB
        EP1["POST /api/v1/telemetry<br/>(ingest)"]
        EP2["GET /api/v1/eaglebots/active<br/>(query)"]
        IH["IngestTrafficDataHandler"]
        QH["GetActiveEagleBotsHandler"]
        EP1 --> IH
        EP2 --> QH
    end

    subgraph Infra["Infrastructure"]
        RC[("Redis Cache<br/>eaglebot:{id}:latest<br/>eaglebots:ids set")]
        MQ["RabbitMQ<br/>exchange: eaglerock.telemetry<br/>routing key: telemetry.received"]
    end

    subgraph Consumers["External Consumers"]
        WA["Web Application<br/>Dashboard"]
        EC["Event Consumer<br/>e.g. analytics / alerting"]
    end

    Devices -->|HTTP POST telemetry JSON| EP1
    IH -->|atomic Lua upsert + 10 min TTL| RC
    IH -->|publish JSON event| MQ
    QH -->|read all latest + filter active| RC
    WA -->|HTTP GET active bots| EP2
    MQ -->|topic subscription| EC
```

---

## Project Structure

The solution follows **Clean Architecture** — dependencies point inward only (Domain has zero external dependencies).

```
EagleRock/
├── EagleRock.Domain/           
│   ├── Entities/               
│   ├── ValueObjects/           
│   ├── Enums/                  
│   └── Rules/                  
│
├── EagleRock.Application/     
│   ├── Abstractions/          
│   ├── Commands/              
│   ├── Queries/               
│   └── DTOs/                  
│
├── EagleRock.Infrastructure/  
│   ├── Caching/               
│   ├── Messaging/             
│   ├── Time/                  
│   └── DependencyInjection/   
│
├── EagleRock.Api/             
│   ├── Endpoints/             
│   ├── Contracts/             
│   ├── Validators/            
│   └── Extensions/            
│
├── EagleRock.Domain.Tests/    
├── EagleRock.Application.Tests
└── EagleRock.Api.Tests/       
```

---

## API Endpoints

| Method | Path | Description | Response |
|--------|------|-------------|----------|
| `POST` | `/api/v1/telemetry` | Ingest telemetry from an EagleBot | `202 Accepted` |
| `GET` | `/api/v1/eaglebots/active` | List all bots active within the last 5 minutes | `200 OK` + JSON array |
| `GET` | `/health` | Health check | `200 OK` |

### Telemetry payload (JSON)

```json
{
  "eagleBotId": "drone-007",
  "latitude": -27.4698,
  "longitude": 153.0251,
  "timestampUtc": "2026-04-07T00:00:00Z",
  "roadName": "Pacific Motorway",
  "direction": "Northbound",
  "trafficFlowRate": 120.5,
  "averageVehicleSpeed": 78.3
}
```

Valid directions: `Northbound`, `Southbound`, `Eastbound`, `Westbound`, `Unknown`

EagleBot identifier
Each EagleBot generates and owns its own unique eagleBotId (e.g., device ID/serial) and includes it in every telemetry payload. EagleRock treats this as an opaque identifier and does not create or mutate it.

---

## Concurrency Design

### Redis — atomic upsert via Lua script

Storing a new telemetry reading requires two Redis operations: writing the JSON payload and registering the bot ID in the tracking set. Without atomicity, two race conditions arise under concurrent load:

1. A concurrent `GET /eaglebots/active` request between the two writes misses the new bot.
2. A crash between the two writes leaves an orphaned key that is never tracked.

**Fix:** Both operations are sent as a single Lua script via `ScriptEvaluateAsync`. Redis executes Lua scripts atomically — no other command runs between `SET` and `SADD`.

```lua
redis.call('SET', @botKey, @payload, 'EX', @ttl)
redis.call('SADD', @idsKey, @botId)
return 1
```

A **10-minute TTL** is also set on each bot key — slightly longer than the 5-minute active window — so stale data is automatically evicted from Redis without manual cleanup.

### RabbitMQ — singleton connection, channel-per-publish


### In-process thread safety

- `IConnectionMultiplexer` (StackExchange.Redis) is designed to be a singleton and is fully thread-safe.
- `InMemoryTelemetryCache` (test double) uses `ConcurrentDictionary` so concurrent integration tests do not race on the internal dictionary resize.

---

## Scalability Notes

| Concern | Approach |
|---------|----------|
| High ingest throughput | Stateless `POST` handler — scales horizontally behind a load balancer |
| Redis contention | Atomic Lua script reduces round-trips from 2 to 1 per ingest |
| RabbitMQ throughput | Singleton connection + channel-per-publish; RabbitMQ handles fanout to consumers |
| Memory growth | 10-min TTL on Redis keys prevents unbounded accumulation from inactive bots |
| Read scalability | `GET /eaglebots/active` reads from Redis with a single `SMEMBERS` + batch `MGET` |
| Clock skew | `ISystemClock` abstraction keeps time injectable — safe for distributed deployments |

---

## Running Locally

### Prerequisites

- .NET 10 SDK
- Docker (for Redis and RabbitMQ)

### Start dependencies

```bash
docker run -d -p 6379:6379 redis:alpine
docker run -d -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

### Run the API

```bash
cd EagleRock.Api
dotnet run
```

The API is available at `http://localhost:5000`. Swagger UI is served at `/swagger` in Development mode.

### Enable RabbitMQ

Set in `appsettings.Development.json` (or environment variable):

```json
{
  "RabbitMq": {
    "Enabled": true,
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "VirtualHost": "/"
  }
}
```

---

## Running Tests

```bash
dotnet test EagleRock.slnx
```

Integration tests in `EagleRock.Api.Tests` use `WebApplicationFactory` with in-memory fakes — no Redis or RabbitMQ required.

### Test coverage summary

| Project | What is tested |
|---------|---------------|
| `EagleRock.Domain.Tests` | `GeoCoordinate` validation (lat/lon bounds, boundary values), `EagleBotActivityRule` (active window, exact boundary) |
| `EagleRock.Application.Tests` | `IngestTrafficDataHandler` (cache + publish called, direction mapping, invalid input), `GetActiveEagleBotsHandler` (filtering, ordering, empty cache, all-inactive) |
| `EagleRock.Api.Tests` | Full HTTP pipeline — happy path, validation errors, inactive bot filtering, **concurrent requests** (proves thread safety) |
