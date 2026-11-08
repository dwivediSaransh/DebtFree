using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class MoneyWireTests : IDisposable
{
    private const string BeyondSafe = "9007199254740993";
    private readonly List<WebApplicationFactory<Program>> _factories = new();

    private sealed class StubOverviewService(string? paise) : IOverviewService
    {
        public Overview GetOverview() => new("INR", paise, null, "test");
    }

    private WebApplicationFactory<Program> CreateFactory(string? paise)
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService>(_ => new StubOverviewService(paise));
                });
            });
        _factories.Add(factory);
        return factory;
    }

    [Fact]
    public async Task BeyondSafeInteger_PreservedAsString()
    {
        using var factory = CreateFactory(BeyondSafe);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { totalOutstandingPaise } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var val = doc.RootElement.GetProperty("data").GetProperty("overview").GetProperty("totalOutstandingPaise");
        Assert.Equal(JsonValueKind.String, val.ValueKind);
        Assert.Equal(BeyondSafe, val.GetString());
    }

    [Fact]
    public async Task ZeroString_PreservedAsString()
    {
        using var factory = CreateFactory("0");
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { totalOutstandingPaise } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var val = doc.RootElement.GetProperty("data").GetProperty("overview").GetProperty("totalOutstandingPaise");
        Assert.Equal(JsonValueKind.String, val.ValueKind);
        Assert.Equal("0", val.GetString());
    }

    [Fact]
    public async Task Null_RemainsNull_NotZero()
    {
        using var factory = CreateFactory(null);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { totalOutstandingPaise } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var val = doc.RootElement.GetProperty("data").GetProperty("overview").GetProperty("totalOutstandingPaise");
        Assert.Equal(JsonValueKind.Null, val.ValueKind);
    }

    [Fact]
    public async Task DefaultProductionRegistration_RemainsSyntheticUnavailable()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { totalOutstandingPaise source } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", body);
        Assert.Contains("\"totalOutstandingPaise\":null", body);
    }

    public void Dispose()
    {
        foreach (var f in _factories) f.Dispose();
    }
}