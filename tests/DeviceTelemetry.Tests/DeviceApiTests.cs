using System.Net;
using System.Net.Http.Json;
using DeviceTelemetry.Api;

namespace DeviceTelemetry.Tests;

public class DeviceApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string UniqueName() => $"sensor-{Guid.NewGuid():N}";

    private async Task<DeviceResponse> CreateDeviceAsync(string? name = null)
    {
        var response = await _client.PostAsJsonAsync("/api/devices", new CreateDeviceRequest(name ?? UniqueName(), "Lab 1"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DeviceResponse>())!;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateDevice_ReturnsCreated_AndDeviceIsListed()
    {
        var name = UniqueName();

        var response = await _client.PostAsJsonAsync("/api/devices", new CreateDeviceRequest(name, "Hall A"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<DeviceResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/devices/{created.Id}", response.Headers.Location?.OriginalString);

        var list = await _client.GetFromJsonAsync<List<DeviceResponse>>("/api/devices");
        Assert.Contains(list!, d => d.Name == name);
    }

    [Fact]
    public async Task CreateDevice_DuplicateName_ReturnsConflict()
    {
        var name = UniqueName();
        await CreateDeviceAsync(name);

        var response = await _client.PostAsJsonAsync("/api/devices", new CreateDeviceRequest(name, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateDevice_EmptyName_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/devices", new CreateDeviceRequest("  ", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetDevice_Unknown_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/devices/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddReading_UnknownDevice_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/devices/999999/readings",
            new CreateReadingRequest(21.5, "C", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddReading_MissingUnit_ReturnsBadRequest()
    {
        var device = await CreateDeviceAsync();

        var response = await _client.PostAsJsonAsync($"/api/devices/{device.Id}/readings",
            new CreateReadingRequest(21.5, null, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Summary_ComputesAggregatesOverTheRequestedRange()
    {
        var device = await CreateDeviceAsync();
        var start = DateTimeOffset.UtcNow.AddHours(-3);

        foreach (var (value, offsetMinutes) in new[] { (10.0, 0), (20.0, 30), (30.0, 60) })
        {
            var response = await _client.PostAsJsonAsync($"/api/devices/{device.Id}/readings",
                new CreateReadingRequest(value, "C", start.AddMinutes(offsetMinutes)));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        // A reading outside the requested range must not be counted.
        await _client.PostAsJsonAsync($"/api/devices/{device.Id}/readings",
            new CreateReadingRequest(999.0, "C", start.AddHours(-10)));

        var from = Uri.EscapeDataString(start.AddMinutes(-1).ToString("o"));
        var to = Uri.EscapeDataString(start.AddMinutes(61).ToString("o"));
        var summary = await _client.GetFromJsonAsync<ReadingSummary>(
            $"/api/devices/{device.Id}/readings/summary?from={from}&to={to}");

        Assert.NotNull(summary);
        Assert.Equal(3, summary.Count);
        Assert.Equal(10.0, summary.Min);
        Assert.Equal(30.0, summary.Max);
        Assert.Equal(20.0, summary.Average);
    }

    [Fact]
    public async Task Summary_WithNoReadings_ReturnsZeroCountAndNulls()
    {
        var device = await CreateDeviceAsync();

        var summary = await _client.GetFromJsonAsync<ReadingSummary>($"/api/devices/{device.Id}/readings/summary");

        Assert.NotNull(summary);
        Assert.Equal(0, summary.Count);
        Assert.Null(summary.Min);
        Assert.Null(summary.Average);
    }

    [Fact]
    public async Task Summary_FromAfterTo_ReturnsBadRequest()
    {
        var device = await CreateDeviceAsync();
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.ToString("o"));
        var to = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(-1).ToString("o"));

        var response = await _client.GetAsync($"/api/devices/{device.Id}/readings/summary?from={from}&to={to}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
