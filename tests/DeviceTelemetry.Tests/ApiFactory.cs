using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DeviceTelemetry.Tests;

/// <summary>Starts the real API against a throwaway SQLite file so tests exercise EF Core and Dapper end to end.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"telemetry-tests-{Guid.NewGuid():N}.db");

    /// <summary>Extra configuration for a particular kind of test run.</summary>
    protected virtual IEnumerable<KeyValuePair<string, string>> ExtraSettings => [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");

        foreach (var (key, value) in ExtraSettings)
            builder.UseSetting(key, value);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { File.Delete(_dbPath); } catch (IOException) { /* temp file, safe to leave behind */ }
    }
}

/// <summary>The same API configured the way the public demo runs: seeded with sample data and read-only.</summary>
public class DemoApiFactory : ApiFactory
{
    protected override IEnumerable<KeyValuePair<string, string>> ExtraSettings =>
    [
        new("Demo:ReadOnly", "true"),
        new("Demo:SeedSampleData", "true"),
    ];
}
