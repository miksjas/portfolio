# Device Telemetry API

Portfolio page and live demo: https://miksjas-telemetry.azurewebsites.net/ (free Azure tier, so the first request after a quiet spell can be slow). The same page is mirrored on GitHub Pages: https://miksjas.github.io/portfolio/

Interactive API explorer (try the endpoints in the browser): https://miksjas-telemetry.azurewebsites.net/demo

OpenAPI description: https://miksjas-telemetry.azurewebsites.net/openapi/v1.json

A small ASP.NET Core API for registering devices and storing their sensor readings. It can also summarise a device's readings over a time range (count, min, max, average).

I wrote it to practise the kind of work I do at my job, where devices send data to a backend over REST.

## Stack

C# on .NET 10, ASP.NET Core minimal APIs, Entity Framework Core, Dapper, PostgreSQL (SQLite for local runs and tests), xUnit, Docker and GitHub Actions.

## How it's put together

- Writes and simple reads use EF Core.
- The summary endpoint uses Dapper with one aggregate SQL query, so it doesn't load every reading into memory.
- The database provider is picked by configuration: SQLite by default, PostgreSQL in Docker Compose.
- Tests: unit tests for input validation, and integration tests that start the real API with `WebApplicationFactory`.
- The app also serves the portfolio page from `wwwroot/index.html` at `/`. `docs/index.html` is a copy for GitHub Pages, and a test fails if the two ever differ.
- CI builds the project, runs the tests and builds the Docker image.

## Running it

Locally, with SQLite (creates `telemetry.db` next to the app):

```bash
dotnet run --project src/DeviceTelemetry.Api
```

With Docker and PostgreSQL, API on `http://localhost:8080`:

```bash
docker compose up --build
```

Tests:

```bash
dotnet test
```

## Endpoints

| Method | Path | What it does |
|---|---|---|
| GET | `/health` | Health check |
| POST | `/api/devices` | Register a device: `{ "name": "press-01", "location": "Hall A" }` |
| GET | `/api/devices` | List devices |
| GET | `/api/devices/{id}` | Get one device |
| POST | `/api/devices/{id}/readings` | Add a reading: `{ "value": 21.5, "unit": "C", "recordedAt": "2026-01-01T10:00:00Z" }` (`recordedAt` is optional) |
| GET | `/api/devices/{id}/readings/summary?from=&to=` | Count, min, max and average over a range (last 24 hours by default) |

Example:

```bash
curl -X POST http://localhost:8080/api/devices -H "Content-Type: application/json" \
  -d '{"name":"press-01","location":"Hall A"}'
curl -X POST http://localhost:8080/api/devices/1/readings -H "Content-Type: application/json" \
  -d '{"value":21.5,"unit":"C"}'
curl http://localhost:8080/api/devices/1/readings/summary
```

## Demo mode

The hosted copy runs with two settings turned on:

- `Demo:ReadOnly=true`: GET requests work, anything else gets a 403.
- `Demo:SeedSampleData=true`: an empty database is filled with three devices and a day of readings on startup.

It runs on the Azure App Service free tier with SQLite on the app's local disk, so the data is recreated every time the app restarts.

## Limitations

- The schema is created on startup with `EnsureCreated()`. A real service would use EF Core migrations.
- There's no authentication or rate limiting.
- Timestamps are stored in UTC.
