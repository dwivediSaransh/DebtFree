using System.Net;
using System.Net.Http.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class ErrorRedactionTests : IDisposable
{
    private const string Sentinel = "PRIVATE_SENTINEL_PATH_OR_ACCOUNT";
    private readonly List<WebApplicationFactory<Program>> _factories = new();

    private sealed class ThrowingOverviewService : IOverviewService
    {
        public Overview GetOverview() => throw new InvalidOperationException(Sentinel);
    }

    private WebApplicationFactory<Program> CreateFactory(string environment)
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment(environment);
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService, ThrowingOverviewService>();
                });
            });
        _factories.Add(factory);
        return factory;
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task ServiceFailure_RedactsPrivateDetails(string environment)
    {
        using var factory = CreateFactory(environment);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { currency totalOutstandingPaise asOf source } }" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(Sentinel, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("InvalidOperationException", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HealthyEndpoint_ReturnsUnavailableNullData()
    {
        using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/graphql", new { query = "{ overview { source totalOutstandingPaise } }" });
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