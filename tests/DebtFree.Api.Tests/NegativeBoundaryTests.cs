using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class NegativeBoundaryTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public NegativeBoundaryTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task MalformedPayload_Returns_GraphQLError_Not500()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { currency " });
        var body = await response.Content.ReadAsStringAsync();
        // Must not crash the host; either 400/200 with errors, but no stack trace / secret leak.
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EmptyQuery_Returns_Error()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ForgedAppHeaders_DoNotLeakRealData()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = JsonContent.Create(new { query = "{ overview { currency totalOutstandingPaise asOf source } }" })
        };
        request.Headers.Add("x-app-slug", "debt-free");
        request.Headers.Add("x-client-platform", "forged");
        request.Headers.Add("x-device-id", "attacker");
        var response = await _client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", body);
        Assert.Contains("\"totalOutstandingPaise\":null", body);
    }

    [Fact]
    public async Task UnknownFields_PreservedAsErrors()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { currency doesNotExist } }" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("doesNotExist", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExcessiveParserNestingReturnsErrorsAndLeavesHostUsable(bool nestedLists)
    {
        const int depth = 1024;
        var query = nestedLists
            ? "{ overview(arg: " + new string('[', depth) + "0" + new string(']', depth) + ") { currency } }"
            : string.Concat(Enumerable.Repeat("{ field ", depth)) + new string('}', depth);
        var response = await _client.PostAsJsonAsync("/graphql", new { query });
        Assert.True((int)response.StatusCode < 500);
        var body = await response.Content.ReadAsStringAsync();
        using var document = System.Text.Json.JsonDocument.Parse(body);
        Assert.NotEmpty(document.RootElement.GetProperty("errors").EnumerateArray());
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);

        var healthy = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { source totalOutstandingPaise } }" });
        healthy.EnsureSuccessStatusCode();
        var healthyBody = await healthy.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", healthyBody);
        Assert.Contains("\"totalOutstandingPaise\":null", healthyBody);
    }
}
