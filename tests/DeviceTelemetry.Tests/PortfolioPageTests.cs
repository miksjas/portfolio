using System.Net;

namespace DeviceTelemetry.Tests;

public class PortfolioPageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Root_ServesThePortfolioPage()
    {
        var response = await _client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Mikołaj Jasiński", html);
    }

    [Fact]
    public async Task Api_StillWorksNextToThePage()
    {
        var response = await _client.GetAsync("/api/devices");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void GitHubPagesCopy_IsIdenticalToTheServedPage()
    {
        var root = FindRepoRoot();
        var served = File.ReadAllText(Path.Combine(root, "src", "DeviceTelemetry.Api", "wwwroot", "index.html"));
        var mirror = File.ReadAllText(Path.Combine(root, "docs", "index.html"));

        Assert.Equal(served, mirror);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DeviceTelemetry.slnx")))
            dir = dir.Parent;

        return dir?.FullName ?? throw new InvalidOperationException("Could not find the repository root.");
    }
}
