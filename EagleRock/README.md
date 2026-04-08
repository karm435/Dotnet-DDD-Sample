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


## Running Locally

### Prerequisites

- .NET 10 SDK
- Docker (for Redis and RabbitMQ)

### Run the API

- use the docker componse up -d to start the docker containers. Use the http file in the api folder to make the requests and test the api.

Note: Swagger is added but I think using http file should be enough to test the app functionality.


### Test coverage summary

| Project | What is tested |
|---------|---------------|
| `EagleRock.Domain.Tests` | `GeoCoordinate` validation (lat/lon bounds, boundary values), `EagleBotActivityRule` (active window, exact boundary) |
| `EagleRock.Application.Tests` | `IngestTrafficDataHandler` (cache + publish called, direction mapping, invalid input), `GetActiveEagleBotsHandler` (filtering, ordering, empty cache, all-inactive) |
| `EagleRock.Api.Tests` | Full HTTP pipeline — happy path, validation errors, inactive bot filtering, **concurrent requests** (proves thread safety) |
