using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class OverviewContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    public OverviewContractTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<JsonDocument> PostQueryAsync(string query, object? variables = null)
    {
        object payload = variables is null ? new { query } : new { query, variables };
        var response = await _client.PostAsJsonAsync("/graphql", payload);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body);
    }

    [Fact]
    public async Task Overview_Parses_Actual_Json_Asserts_Inr_NullMoney_NullDate_UnavailableSource()
    {
        using var doc = await PostQueryAsync("{ overview { currency totalOutstandingPaise asOf source } }");
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Overview_Alias_Selection_Works()
    {
        using var doc = await PostQueryAsync("{ o: overview { currency source } }");
        var o = doc.RootElement.GetProperty("data").GetProperty("o");
        Assert.Equal("INR", o.GetProperty("currency").GetString());
        Assert.Equal("unavailable", o.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Overview_NamedOperation_Works()
    {
        using var doc = await PostQueryAsync("query GetOverview { overview { currency source } }");
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Overview_SparseFieldSelection_OnlyRequestedFieldsPresent()
    {
        using var doc = await PostQueryAsync("{ overview { source } }");
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
        Assert.False(overview.TryGetProperty("currency", out _));
        Assert.False(overview.TryGetProperty("totalOutstandingPaise", out _));
        Assert.False(overview.TryGetProperty("asOf", out _));
    }

    [Fact]
    public async Task Overview_InvalidVariable_ReturnsError()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new
        {
            query = "query Get($x: Int!) { overview { currency } }",
            variables = new { x = "not-an-int" }
        });
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
    }

    [Fact]
    public async Task Overview_InvalidSelection_ReturnsError()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "{ overview { currency doesNotExist } }" });
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateArray());
    }

    [Fact]
    public async Task Overview_PreservesNullMoneyAndDates()
    {
        using var doc = await PostQueryAsync("{ overview { totalOutstandingPaise asOf } }");
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
    }
}