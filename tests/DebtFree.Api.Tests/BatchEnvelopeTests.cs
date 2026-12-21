using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class BatchEnvelopeTests : IDisposable
{
    private readonly List<WebApplicationFactory<Program>> _factories = new();

    private sealed class CountingOverviewService : IOverviewService
    {
        private int _invocations;
        public int Invocations => _invocations;

        public Overview GetOverview()
        {
            Interlocked.Increment(ref _invocations);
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

    private static void AssertRejectedBatchResponse(
        HttpResponseMessage response,
        string body,
        string expectedErrorCode,
        CountingOverviewService service)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, service.Invocations);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(body);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
        Assert.False(doc.RootElement.TryGetProperty("data", out _));
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        var errorList = errors.EnumerateArray().ToList();
        Assert.NotEmpty(errorList);
        foreach (var err in errorList)
        {
            Assert.True(err.TryGetProperty("message", out var msg));
            Assert.False(string.IsNullOrWhiteSpace(msg.GetString()));
        }

        Assert.Contains(errorList, err =>
            err.TryGetProperty("extensions", out var ext) &&
            ext.TryGetProperty("code", out var code) &&
            code.GetString() == expectedErrorCode);
    }

    [Fact]
    public async Task EmptyArrayEnvelope_IsRejectedWith400_HC0009_AndZeroResolverInvocations()
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent("[]", Encoding.UTF8, "application/json")
        };

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        AssertRejectedBatchResponse(response, body, "HC0009", svc);
    }

    [Theory]
    [InlineData("[{\"query\":\"{ overview { currency } }\"},{\"query\":\"{ overview { source } }\"}]")]
    [InlineData("[{\"query\":\"{ overview { currency } }\"},{\"query\":\"{ overview { doesNotExist } }\"}]")]
    [InlineData("[{\"query\":\"{ overview { doesNotExist } }\"},{\"query\":\"{ overview { currency } }\"}]")]
    public async Task MultiOperationAndMixedSchemaValidityBatchArrays_AreRejectedByDefaultWith400_HC0009_AndZeroResolverInvocations(string rawJson)
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent(rawJson, Encoding.UTF8, "application/json")
        };

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        AssertRejectedBatchResponse(response, body, "HC0009", svc);
    }

    [Theory]
    [InlineData("[{\"query\":\"{ overview { currency } }\"},{\"query\":\"\"}]")]
    [InlineData("[{},{\"query\":\"{ overview { source } }\"}]")]
    [InlineData("[{\"query\":\"{ overview { currency } }\"},{\"query\":\"{ overview { currency \"}]")]
    [InlineData("[{\"query\":\"{ overview { currency } }\"}, 42]")]
    [InlineData("[null,{\"query\":\"{ overview { currency } }\"}]")]
    [InlineData("[{\"query\":\"{ overview { currency } }\"")]
    public async Task MalformedOrMissingQueryArrayEnvelopes_AreRejectedByParserWith400_HC0011_AndZeroResolverInvocations(string rawJson)
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent(rawJson, Encoding.UTF8, "application/json")
        };

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        AssertRejectedBatchResponse(response, body, "HC0011", svc);
    }

    [Fact]
    public async Task SingleElementArrayEnvelope_ExecutesSingleOperationOnce_AndInvalidSingleElementExecutesZeroTimes()
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();

        using var invalidRequest = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent("[{\"query\":\"{ overview { doesNotExist } }\"}]", Encoding.UTF8, "application/json")
        };
        using var invalidResponse = await client.SendAsync(invalidRequest);
        var invalidBody = await invalidResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal(0, svc.Invocations);
        using (var invalidDoc = JsonDocument.Parse(invalidBody))
        {
            Assert.False(invalidDoc.RootElement.TryGetProperty("data", out _));
            Assert.True(invalidDoc.RootElement.TryGetProperty("errors", out var errs));
            Assert.NotEmpty(errs.EnumerateArray());
        }

        using var validRequest = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent("[{\"query\":\"{ overview { currency totalOutstandingPaise asOf source } }\"}]", Encoding.UTF8, "application/json")
        };
        using var validResponse = await client.SendAsync(validRequest);
        validResponse.EnsureSuccessStatusCode();
        var validBody = await validResponse.Content.ReadAsStringAsync();

        using var validDoc = JsonDocument.Parse(validBody);
        Assert.Equal(JsonValueKind.Object, validDoc.RootElement.ValueKind);
        Assert.False(validDoc.RootElement.TryGetProperty("errors", out _));
        var overview = validDoc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task OperationBatchingQueryParameter_IsRejectedWith400_HC0009_AndHealthySingleRequestFollowupSucceeds()
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();
        const string twoOps = "query GetOverview { overview { currency } } query GetOther { overview { source } }";

        using var batchResponse = await client.PostAsJsonAsync(
            "/graphql?batchOperations=[GetOverview,GetOther]",
            new { query = twoOps });
        var batchBody = await batchResponse.Content.ReadAsStringAsync();

        AssertRejectedBatchResponse(batchResponse, batchBody, "HC0009", svc);

        using var singleResponse = await client.PostAsJsonAsync(
            "/graphql",
            new { query = "{ overview { currency totalOutstandingPaise asOf source } }" });
        singleResponse.EnsureSuccessStatusCode();
        var singleBody = await singleResponse.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(singleBody);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
        Assert.Equal(1, svc.Invocations);
    }

    public void Dispose()
    {
        foreach (var factory in _factories)
        {
            factory.Dispose();
        }
    }
}
