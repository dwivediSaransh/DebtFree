using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class DateTimeWireTests : IDisposable
{
    private readonly List<WebApplicationFactory<Program>> _factories = new();

    private sealed class StubOverviewService(DateTimeOffset? asOf) : IOverviewService
    {
        public Overview GetOverview() => new("INR", null, asOf, "test");
    }

    private WebApplicationFactory<Program> CreateFactory(DateTimeOffset? asOf)
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService>(_ => new StubOverviewService(asOf));
                });
            });
        _factories.Add(factory);
        return factory;
    }

    [Fact]
    public async Task UtcTimestamp_SerializedAsIso8601Utc()
    {
        var instant = new DateTimeOffset(2024, 6, 15, 10, 30, 45, TimeSpan.Zero);
        using var factory = CreateFactory(instant);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { asOf } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var val = doc.RootElement.GetProperty("data").GetProperty("overview").GetProperty("asOf");
        Assert.Equal(JsonValueKind.String, val.ValueKind);
        var parsed = DateTimeOffset.Parse(val.GetString()!);
        Assert.Equal(instant.UtcDateTime, parsed.UtcDateTime);
        Assert.Equal(TimeSpan.Zero, parsed.Offset);
    }

    [Fact]
    public async Task NonZeroOffset_PreservesInstantAndDeclaredOffset()
    {
        var instant = new DateTimeOffset(2024, 6, 15, 10, 30, 45, TimeSpan.FromHours(5) + TimeSpan.FromMinutes(30));
        using var factory = CreateFactory(instant);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { asOf } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var val = doc.RootElement.GetProperty("data").GetProperty("overview").GetProperty("asOf");
        Assert.Equal(JsonValueKind.String, val.ValueKind);
        var parsed = DateTimeOffset.Parse(val.GetString()!);
        Assert.Equal(instant.UtcDateTime, parsed.UtcDateTime);
        Assert.Equal(instant.Offset, parsed.Offset);
    }

    [Fact]
    public async Task Null_RemainsNull_NotCurrentDate()
    {
        using var factory = CreateFactory(null);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { asOf } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var val = doc.RootElement.GetProperty("data").GetProperty("overview").GetProperty("asOf");
        Assert.Equal(JsonValueKind.Null, val.ValueKind);
    }

    [Fact]
    public async Task SparseSelection_OmitsAsOf()
    {
        using var factory = CreateFactory(new DateTimeOffset(2024, 6, 15, 10, 30, 45, TimeSpan.Zero));
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { source } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.False(overview.TryGetProperty("asOf", out _));
    }

    [Fact]
    public async Task DefaultProductionRegistration_RemainsSyntheticUnavailable()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { asOf source } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", body);
        Assert.Contains("\"asOf\":null", body);
    }

    public void Dispose()
    {
        foreach (var f in _factories) f.Dispose();
    }
}
