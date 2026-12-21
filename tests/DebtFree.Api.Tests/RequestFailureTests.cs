using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Text;
using System.Text.Json;
using Xunit;

public class RequestFailureTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RequestFailureTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task MalformedJson_Returns400_StructuredError_NoOverviewData()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent("{ not valid json", Encoding.UTF8, "application/json")
        };
        var response = await _client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"source\":\"unavailable\"", body);
        Assert.DoesNotContain("totalOutstandingPaise", body);
    }

    [Fact]
    public async Task EmptyQuery_Returns400_StructuredError_NoOverviewData()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"source\":\"unavailable\"", body);
    }

    [Fact]
    public async Task MalformedDocument_Returns400_StructuredError()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { currency " });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnknownField_Returns400_StructuredError_NoOverviewData()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { currency doesNotExist } }" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
        Assert.Contains("doesNotExist", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"source\":\"unavailable\"", body);
    }

    [Fact]
    public async Task WrongContentType_Returns404_NoInternalError()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent("{ \"query\": \"{ overview { currency } }\" }", Encoding.UTF8, "text/plain")
        };
        var response = await _client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidQuery_StillSucceeds()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { source totalOutstandingPaise } }" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", body);
        Assert.Contains("\"totalOutstandingPaise\":null", body);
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
        using var document = JsonDocument.Parse(body);
        Assert.NotEmpty(document.RootElement.GetProperty("errors").EnumerateArray());
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);

        var healthy = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { source totalOutstandingPaise } }" });
        healthy.EnsureSuccessStatusCode();
        var healthyBody = await healthy.Content.ReadAsStringAsync();
        Assert.Contains("\"source\":\"unavailable\"", healthyBody);
        Assert.Contains("\"totalOutstandingPaise\":null", healthyBody);
    }
}