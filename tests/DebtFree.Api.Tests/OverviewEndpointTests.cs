using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class OverviewEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    public OverviewEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Overview_Returns_Unavailable_Synthetic()
    {
        var query = new { query = "{ overview { currency totalOutstandingPaise asOf source } }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", body);
        Assert.Contains("\"totalOutstandingPaise\":null", body);
    }
}
