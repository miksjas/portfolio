using System.Net;

namespace DeviceTelemetry.Tests;

public class ExplorerTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task OpenApiDescription_ListsTheEndpoints()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Device Telemetry API", json);
        Assert.Contains("/api/devices", json);
        Assert.Contains("/api/devices/{id}/readings/summary", json);
    }

    [Fact]
    public async Task Explorer_IsServedAsAWebPage()
    {
        var response = await _client.GetAsync("/demo");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PortfolioPage_LinksToTheExplorer_NotToRawJson()
    {
        var html = await _client.GetStringAsync("/");

        Assert.Contains("miksjas-telemetry.azurewebsites.net/demo", html);
        Assert.DoesNotContain("href=\"https://miksjas-telemetry.azurewebsites.net/api/", html);
    }
}
