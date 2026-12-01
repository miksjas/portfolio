# Device Telemetry API

Portfolio page: https://miksjas.github.io/portfolio/

A small ASP.NET Core Web API for registering devices and collecting their sensor readings, with a summary endpoint (count, min, max, average over a time range).

It is a compact demo of the stack I work with: **C# / .NET 9, ASP.NET Core minimal APIs, Entity Framework Core, Dapper, PostgreSQL, xUnit, Docker and GitHub Actions**. It was inspired by the device-to-backend data exchange I do at work.

## What it shows

- **REST API** with proper status codes (201 with `Location`, 400, 404, 409).
- **EF Core** for writes and simple reads (`Devices`, `Readings`, indexes, a unique device name).
- **Dapper** for the aggregate read, one SQL query instead of loading entities.
- **Two database providers** chosen by configuration: SQLite for local runs and tests, PostgreSQL for Docker.
- **Tests (xUnit):** unit tests for validation and integration tests that start the real API with `WebApplicationFactory`.
- **Docker and Docker Compose** with a PostgreSQL health check, and **GitHub Actions** CI that builds, tests and builds the image.

## Run it

Locally (SQLite, creates `telemetry.db` next to the app):

```bash
dotnet run --project src/DeviceTelemetry.Api
```

With Docker (PostgreSQL), API on `http://localhost:8080`:

```bash
docker compose up --build
```

Run the tests:

```bash
dotnet test
```

## Endpoints

| Method | Path | Description |
|---|---|---|
| GET | `/health` | Health check |
| POST | `/api/devices` | Register a device `{ "name": "press-01", "location": "Hall A" }` |
| GET | `/api/devices` | List devices |
| GET | `/api/devices/{id}` | Get one device |
| POST | `/api/devices/{id}/readings` | Add a reading `{ "value": 21.5, "unit": "C", "recordedAt": "2026-01-01T10:00:00Z" }` (`recordedAt` is optional) |
| GET | `/api/devices/{id}/readings/summary?from=&to=` | Count, min, max and average of readings in a range (default: last 24 hours) |

Example:

```bash
curl -X POST http://localhost:8080/api/devices -H "Content-Type: application/json" \
  -d '{"name":"press-01","location":"Hall A"}'
curl -X POST http://localhost:8080/api/devices/1/readings -H "Content-Type: application/json" \
  -d '{"value":21.5,"unit":"C"}'
curl http://localhost:8080/api/devices/1/readings/summary
```

## Design notes and limitations

- The schema is created with `EnsureCreated()` to keep the demo small. A real service would use EF Core migrations.
- There is no authentication or rate limiting, since this is a demo.
- Readings are stored in UTC.
