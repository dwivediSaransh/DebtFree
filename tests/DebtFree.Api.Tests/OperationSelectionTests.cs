using System.Net.Http.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Xunit;

public class OperationSelectionTests : IDisposable
{
    private readonly List<WebApplicationFactory<Program>> _factories = new();

    private sealed class CountingOverviewService : IOverviewService
    {
        public int Invocations { get; private set; }
        public Overview GetOverview()
        {
            Invocations++;
            return new("INR", null, null, "unavailable");
        }
    }

    private WebApplicationFactory<Program> CreateFactory(out CountingOverviewService service)
    {
        var svc = new CountingOverviewService();
        service = svc;
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService>(svc);
                });
            });
        _factories.Add(factory);
        return factory;
    }

    private static string TwoOpDoc =>
        "query GetOverview { overview { currency } } " +
        "query GetOther { overview { source } }";

    [Fact]
    public async Task OperationName_Selects_FirstOperation_Only()
    {
        var factory = CreateFactory(out var svc);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new
        {
            query = TwoOpDoc,
            operationName = "GetOverview"
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("data", out var data));
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var overview = data.GetProperty("overview");
        Assert.True(overview.TryGetProperty("currency", out var currency));
        Assert.Equal("INR", currency.GetString());
        Assert.False(overview.TryGetProperty("source", out _));
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task OperationName_Selects_SecondOperation_Only()
    {
        var factory = CreateFactory(out var svc);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new
        {
            query = TwoOpDoc,
            operationName = "GetOther"
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("data", out var data));
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var overview = data.GetProperty("overview");
        Assert.True(overview.TryGetProperty("source", out var source));
        Assert.Equal("unavailable", source.GetString());
        Assert.False(overview.TryGetProperty("currency", out _));
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task MissingOperationName_WithMultipleOps_ReturnsError()
    {
        var factory = CreateFactory(out var svc);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = TwoOpDoc });
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
        foreach (var err in errors.EnumerateArray())
        {
            Assert.True(err.TryGetProperty("message", out var msg));
            Assert.False(string.IsNullOrWhiteSpace(msg.GetString()));
        }
        Assert.False(doc.RootElement.TryGetProperty("data", out _));
        Assert.Equal(0, svc.Invocations);
    }

    [Fact]
    public async Task UnknownOperationName_ReturnsError()
    {
        var factory = CreateFactory(out var svc);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new
        {
            query = TwoOpDoc,
            operationName = "DoesNotExist"
        });
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
        foreach (var err in errors.EnumerateArray())
        {
            Assert.True(err.TryGetProperty("message", out var msg));
            Assert.False(string.IsNullOrWhiteSpace(msg.GetString()));
        }
        Assert.False(doc.RootElement.TryGetProperty("data", out _));
        Assert.Equal(0, svc.Invocations);
    }

    [Fact]
    public async Task BooleanVariable_SkipInclude_HealthyFollowup()
    {
        var factory = CreateFactory(out var svc);
        var client = factory.CreateClient();

        var docQuery = "query Q($skip: Boolean!, $include: Boolean!) { overview { currency @skip(if: $skip) source @include(if: $include) } }";

        var response = await client.PostAsJsonAsync("/graphql", new
        {
            query = docQuery,
            variables = new { skip = true, include = false }
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.False(overview.TryGetProperty("currency", out _));
        Assert.False(overview.TryGetProperty("source", out _));
        Assert.Equal(1, svc.Invocations);

        var response2 = await client.PostAsJsonAsync("/graphql", new
        {
            query = docQuery,
            variables = new { skip = false, include = true }
        });
        response2.EnsureSuccessStatusCode();
        var body2 = await response2.Content.ReadAsStringAsync();
        using var doc2 = JsonDocument.Parse(body2);
        Assert.False(doc2.RootElement.TryGetProperty("errors", out _));
        var overview2 = doc2.RootElement.GetProperty("data").GetProperty("overview");
        Assert.True(overview2.TryGetProperty("currency", out var c2));
        Assert.Equal("INR", c2.GetString());
        Assert.True(overview2.TryGetProperty("source", out var s2));
        Assert.Equal("unavailable", s2.GetString());
        Assert.Equal(2, svc.Invocations);

        var response3 = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { source } }" });
        response3.EnsureSuccessStatusCode();
        var body3 = await response3.Content.ReadAsStringAsync();
        using var doc3 = JsonDocument.Parse(body3);
        Assert.False(doc3.RootElement.TryGetProperty("errors", out _));
        var overview3 = doc3.RootElement.GetProperty("data").GetProperty("overview");
        Assert.True(overview3.TryGetProperty("source", out var s3));
        Assert.Equal("unavailable", s3.GetString());
        Assert.Equal(3, svc.Invocations);
    }

    public void Dispose()
    {
        foreach (var f in _factories) f.Dispose();
    }
}
