using System.Net;
using System.Net.Http.Json;
using DeviceTelemetry.Api;
using DeviceTelemetry.Api.Data;

namespace DeviceTelemetry.Tests;

public class DemoModeTests(DemoApiFactory factory) : IClassFixture<DemoApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Startup_SeedsTheSampleDevices()
    {
        var devices = await _client.GetFromJsonAsync<List<DeviceResponse>>("/api/devices");

        Assert.NotNull(devices);
        Assert.Equal(["press-01", "oven-02", "lab-fridge-03"], devices.Select(d => d.Name).ToArray());
    }

    [Fact]
    public async Task SeededDevice_HasADayOfReadings_InTheDefaultSummary()
    {
        var devices = await _client.GetFromJsonAsync<List<DeviceResponse>>("/api/devices");
        var press = devices!.Single(d => d.Name == "press-01");

        var summary = await _client.GetFromJsonAsync<ReadingSummary>($"/api/devices/{press.Id}/readings/summary");

        Assert.NotNull(summary);
        Assert.Equal(SampleData.ReadingsPerDevice, summary.Count);
        Assert.InRange(summary.Average!.Value, 55, 70);
    }

    [Fact]
    public async Task Reads_AreAllowed()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RegisteringADevice_IsRefused()
    {
        var response = await _client.PostAsJsonAsync("/api/devices", new CreateDeviceRequest("new-device", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddingAReading_IsRefused_AndNothingIsStored()
    {
        var devices = await _client.GetFromJsonAsync<List<DeviceResponse>>("/api/devices");
        var press = devices!.Single(d => d.Name == "press-01");

        var response = await _client.PostAsJsonAsync($"/api/devices/{press.Id}/readings",
            new CreateReadingRequest(99.9, "C", null));
        var summary = await _client.GetFromJsonAsync<ReadingSummary>($"/api/devices/{press.Id}/readings/summary");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(SampleData.ReadingsPerDevice, summary!.Count);
    }
}
