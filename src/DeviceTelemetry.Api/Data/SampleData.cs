using Microsoft.EntityFrameworkCore;

namespace DeviceTelemetry.Api.Data;

/// <summary>Fills an empty database with a few devices and a day of readings, for the public demo.</summary>
public static class SampleData
{
    public const int ReadingsPerDevice = 48;

    public static async Task SeedAsync(TelemetryDbContext db)
    {
        if (await db.Devices.AnyAsync())
            return;

        var random = new Random(42);
        var now = DateTime.UtcNow;
        var devices = new[]
        {
            (Name: "press-01", Location: "Hall A", Baseline: 62.0),
            (Name: "oven-02", Location: "Hall B", Baseline: 180.0),
            (Name: "lab-fridge-03", Location: "Lab 1", Baseline: 4.0),
        };

        foreach (var d in devices)
        {
            var device = new Device { Name = d.Name, Location = d.Location, CreatedAt = now };
            for (var i = 0; i < ReadingsPerDevice; i++)
            {
                var drift = Math.Sin(i / 6.0) * d.Baseline * 0.03;
                var noise = (random.NextDouble() - 0.5) * 0.5;
                device.Readings.Add(new Reading
                {
                    Unit = "C",
                    RecordedAt = now.AddMinutes(-30 * i),
                    Value = Math.Round(d.Baseline + drift + noise, 2),
                });
            }
            db.Devices.Add(device);
        }

        await db.SaveChangesAsync();
    }
}
