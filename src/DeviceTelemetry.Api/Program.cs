using Dapper;
using DeviceTelemetry.Api;
using DeviceTelemetry.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=telemetry.db";

builder.Services.AddDbContext<TelemetryDbContext>(options =>
{
    if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        options.UseNpgsql(connectionString);
    else
        options.UseSqlite(connectionString);
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "Device Telemetry API",
            Version = "v1",
            Description =
                "Register devices, post sensor readings and get a summary (count, min, max, average) over a time range.\n\n" +
                "This hosted copy is a read-only demo. It starts with three sample devices and a day of readings, " +
                "and any request that would change data (every POST) returns 403.",
        };
        return Task.CompletedTask;
    });
});

var app = builder.Build();

var readOnlyDemo = builder.Configuration.GetValue<bool>("Demo:ReadOnly");
var seedSampleData = builder.Configuration.GetValue<bool>("Demo:SeedSampleData");

// EnsureCreated keeps this demo small. A production service would use EF Core migrations instead.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TelemetryDbContext>();
    db.Database.EnsureCreated();
    if (seedSampleData)
        await SampleData.SeedAsync(db);
}

if (readOnlyDemo)
{
    // Public demo: reads are allowed, anything that would change data is refused.
    app.Use(async (context, next) =>
    {
        if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
        {
            await next();
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new ErrorResponse("This demo is read-only."));
    });
}

// Serves the portfolio page (wwwroot/index.html) at the site root, next to the API.
app.UseDefaultFiles();
app.UseStaticFiles();

// The OpenAPI description lives at /openapi/v1.json and the interactive explorer at /demo.
app.MapOpenApi();
app.MapScalarApiReference("/demo", options =>
{
    options.WithTitle("Device Telemetry API");
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithTags("Health")
    .WithSummary("Health check");

var devices = app.MapGroup("/api/devices").WithTags("Devices");

devices.MapPost("/", async (CreateDeviceRequest request, TelemetryDbContext db) =>
    {
        if (RequestValidator.Validate(request) is { } error)
            return Results.BadRequest(new ErrorResponse(error));

        var name = request.Name!.Trim();
        if (await db.Devices.AnyAsync(d => d.Name == name))
            return Results.Conflict(new ErrorResponse($"A device named '{name}' already exists."));

        var device = new Device { Name = name, Location = request.Location?.Trim(), CreatedAt = DateTime.UtcNow };
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        return Results.Created($"/api/devices/{device.Id}", ToResponse(device));
    })
    .WithSummary("Register a device")
    .WithDescription("Names must be unique. Returns 409 if a device with the same name already exists.")
    .Produces<DeviceResponse>(StatusCodes.Status201Created)
    .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
    .Produces<ErrorResponse>(StatusCodes.Status409Conflict);

devices.MapGet("/", async (TelemetryDbContext db) =>
    {
        var items = await db.Devices.AsNoTracking().OrderBy(d => d.Id).ToListAsync();
        return Results.Ok(items.Select(ToResponse));
    })
    .WithSummary("List devices")
    .Produces<List<DeviceResponse>>();

devices.MapGet("/{id:int}", async (int id, TelemetryDbContext db) =>
    {
        var device = await db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        return device is null ? Results.NotFound() : Results.Ok(ToResponse(device));
    })
    .WithSummary("Get one device")
    .Produces<DeviceResponse>()
    .Produces(StatusCodes.Status404NotFound);

devices.MapPost("/{id:int}/readings", async (int id, CreateReadingRequest request, TelemetryDbContext db) =>
    {
        if (!await db.Devices.AnyAsync(d => d.Id == id))
            return Results.NotFound();

        if (RequestValidator.Validate(request) is { } error)
            return Results.BadRequest(new ErrorResponse(error));

        var reading = new Reading
        {
            DeviceId = id,
            Value = request.Value,
            Unit = request.Unit!.Trim(),
            RecordedAt = (request.RecordedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
        };
        db.Readings.Add(reading);
        await db.SaveChangesAsync();

        return Results.Created(
            $"/api/devices/{id}/readings/{reading.Id}",
            new ReadingResponse(reading.Id, reading.DeviceId, reading.Value, reading.Unit, reading.RecordedAt));
    })
    .WithSummary("Add a reading")
    .WithDescription("`recordedAt` is optional and defaults to now. It cannot be more than a few minutes in the future.")
    .Produces<ReadingResponse>(StatusCodes.Status201Created)
    .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

// Reads go through Dapper: one aggregate query is simpler and faster than loading entities.
devices.MapGet("/{id:int}/readings/summary", async (int id, DateTimeOffset? from, DateTimeOffset? to, TelemetryDbContext db) =>
    {
        if (!await db.Devices.AnyAsync(d => d.Id == id))
            return Results.NotFound();

        var rangeEnd = (to ?? DateTimeOffset.UtcNow).UtcDateTime;
        var rangeStart = (from ?? DateTimeOffset.UtcNow.AddHours(-24)).UtcDateTime;
        if (rangeStart > rangeEnd)
            return Results.BadRequest(new ErrorResponse("'from' must not be later than 'to'."));

        const string sql = """
            SELECT COUNT(*) AS Count, MIN("Value") AS Min, MAX("Value") AS Max, AVG("Value") AS Average
            FROM "Readings"
            WHERE "DeviceId" = @DeviceId AND "RecordedAt" >= @From AND "RecordedAt" <= @To
            """;

        var connection = db.Database.GetDbConnection();
        var row = await connection.QuerySingleAsync<SummaryRow>(sql, new { DeviceId = id, From = rangeStart, To = rangeEnd });

        return Results.Ok(new ReadingSummary(id, row.Count, row.Min, row.Max, row.Average));
    })
    .WithSummary("Summarise a device's readings")
    .WithDescription("Count, minimum, maximum and average over a time range. Defaults to the last 24 hours.")
    .Produces<ReadingSummary>()
    .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

app.Run();

static DeviceResponse ToResponse(Device d) => new(d.Id, d.Name, d.Location, d.CreatedAt);

// Mapped by Dapper from the aggregate query above.
internal sealed class SummaryRow
{
    public long Count { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double? Average { get; set; }
}

// Makes the entry point visible to WebApplicationFactory in the test project.
public partial class Program;
