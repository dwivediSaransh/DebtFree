using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DebtFree.Api;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

public class RequestBudgetTests : IDisposable
{
    private readonly List<IDisposable> _disposables = new();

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

    private sealed class ChunkedUtf8Content : HttpContent
    {
        private readonly byte[] _bytes;

        public ChunkedUtf8Content(byte[] bytes)
        {
            _bytes = bytes;
            Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            => stream.WriteAsync(_bytes, 0, _bytes.Length);

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private (HttpClient Client, Uri BaseAddress, CountingOverviewService Service, IServiceProvider Services) CreateKestrelHost()
    {
        var svc = new CountingOverviewService();
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("urls", "http://127.0.0.1:0");
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService>(svc);
                });
            });
        factory.UseKestrel();
        _disposables.Add(factory);

        var client = factory.CreateClient();
        _disposables.Add(client);

        var addresses = factory.Services
            .GetRequiredService<IServer>()
            .Features
            .Get<IServerAddressesFeature>()!
            .Addresses;
        var address = Assert.Single(addresses);
        var uri = new Uri(address);
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("127.0.0.1", uri.Host);
        Assert.True(uri.Port > 0);

        return (client, uri, svc, factory.Services);
    }

    private static byte[] BuildExactSizeOverviewPayload(int targetBytes)
    {
        const string prefix = "{\"query\":\"{ overview { currency totalOutstandingPaise asOf source } }\"";
        const string suffix = "}";
        var baseBytes = Encoding.UTF8.GetByteCount(prefix) + Encoding.UTF8.GetByteCount(suffix);
        if (targetBytes < baseBytes)
            throw new ArgumentOutOfRangeException(nameof(targetBytes));

        var padding = new string(' ', targetBytes - baseBytes);
        var bytes = Encoding.UTF8.GetBytes(prefix + padding + suffix);
        Assert.Equal(targetBytes, bytes.Length);
        return bytes;
    }

    private static byte[] BuildShallowWideJsonPayload(int minimumBytes)
    {
        var sb = new StringBuilder();
        sb.Append("{\"query\":\"{ overview { currency source } }\",\"variables\":{");
        var index = 0;
        while (sb.Length < minimumBytes)
        {
            if (index > 0) sb.Append(',');
            sb.Append("\"k").Append(index).Append("\":\"vvvvvvvvvv\"");
            index++;
        }
        sb.Append("}}");
        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        Assert.True(bytes.Length > LocalOnlyHost.MaxRequestBodyBytes);
        return bytes;
    }

    private static void AssertHealthyOverviewBody(string body)
    {
        using var doc = JsonDocument.Parse(body);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
    }

    private static void AssertSafeOverBudgetGraphQLRejection(
        HttpResponseMessage response,
        string body,
        CountingOverviewService service,
        string expectedMessageSubstring,
        string expectedCode)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, service.Invocations);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("totalOutstandingPaise", body);

        using var doc = JsonDocument.Parse(body);
        Assert.False(doc.RootElement.TryGetProperty("data", out _));
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        var errList = errors.EnumerateArray().ToList();
        Assert.NotEmpty(errList);
        Assert.Contains(errList, err =>
            err.TryGetProperty("message", out var msg) &&
            (msg.GetString() ?? string.Empty).Contains(expectedMessageSubstring, StringComparison.OrdinalIgnoreCase) &&
            err.TryGetProperty("extensions", out var ext) &&
            ext.TryGetProperty("code", out var code) &&
            code.GetString() == expectedCode);
    }

    [Fact]
    public void HostConfiguresConservativeRequestBodyBudgetOnKestrel()
    {
        Assert.Equal(16 * 1024, LocalOnlyHost.MaxRequestBodyBytes);
        var (_, _, _, services) = CreateKestrelHost();
        var kestrel = services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;
        Assert.Equal(LocalOnlyHost.MaxRequestBodyBytes, kestrel.Limits.MaxRequestBodySize);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16 * 1024 - 1)]
    [InlineData(16 * 1024)]
    public async Task KestrelLoopback_NormalAndExactNearBoundaryValidPayloads_Succeed(int targetBytes)
    {
        var (client, baseUri, svc, _) = CreateKestrelHost();
        var payload = targetBytes == 0
            ? Encoding.UTF8.GetBytes("{\"query\":\"{ overview { currency totalOutstandingPaise asOf source } }\"}")
            : BuildExactSizeOverviewPayload(targetBytes);

        using var content = new ByteArrayContent(payload);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };

        using var response = await client.PostAsync(new Uri(baseUri, "/graphql"), content);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertHealthyOverviewBody(body);
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task KestrelLoopback_ExactOverBudgetByOneByte_IsRejectedBeforeResolver_AndFollowUpSucceeds()
    {
        var (client, baseUri, svc, _) = CreateKestrelHost();
        var overBudget = BuildExactSizeOverviewPayload(LocalOnlyHost.MaxRequestBodyBytes + 1);

        using var content = new ByteArrayContent(overBudget);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };

        using var rejected = await client.PostAsync(new Uri(baseUri, "/graphql"), content);
        var rejectedBody = await rejected.Content.ReadAsStringAsync();

        AssertSafeOverBudgetGraphQLRejection(
            rejected,
            rejectedBody,
            svc,
            $"The max request body size is {LocalOnlyHost.MaxRequestBodyBytes} bytes.",
            "HC0012");

        using var followUp = await client.PostAsJsonAsync(
            new Uri(baseUri, "/graphql"),
            new { query = "{ overview { currency totalOutstandingPaise asOf source } }" });
        followUp.EnsureSuccessStatusCode();
        AssertHealthyOverviewBody(await followUp.Content.ReadAsStringAsync());
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task KestrelLoopback_ShallowVeryWideJsonOverBudget_IsRejectedBeforeResolver_AndFollowUpSucceeds()
    {
        var (client, baseUri, svc, _) = CreateKestrelHost();
        var widePayload = BuildShallowWideJsonPayload(LocalOnlyHost.MaxRequestBodyBytes + 2048);

        using var content = new ByteArrayContent(widePayload);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };

        using var rejected = await client.PostAsync(new Uri(baseUri, "/graphql"), content);
        var rejectedBody = await rejected.Content.ReadAsStringAsync();

        AssertSafeOverBudgetGraphQLRejection(
            rejected,
            rejectedBody,
            svc,
            $"The max request body size is {LocalOnlyHost.MaxRequestBodyBytes} bytes.",
            "HC0012");

        using var followUp = await client.PostAsJsonAsync(
            new Uri(baseUri, "/graphql"),
            new { query = "{ overview { currency totalOutstandingPaise asOf source } }" });
        followUp.EnsureSuccessStatusCode();
        AssertHealthyOverviewBody(await followUp.Content.ReadAsStringAsync());
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task KestrelLoopback_ChunkedOverBudgetWithoutContentLength_IsRejectedBeforeResolver_AndFollowUpSucceeds()
    {
        var (client, baseUri, svc, _) = CreateKestrelHost();
        var overBudget = BuildExactSizeOverviewPayload(LocalOnlyHost.MaxRequestBodyBytes + 1);

        using var chunked = new ChunkedUtf8Content(overBudget);
        using var rejected = await client.PostAsync(new Uri(baseUri, "/graphql"), chunked);
        var rejectedBody = await rejected.Content.ReadAsStringAsync();

        AssertSafeOverBudgetGraphQLRejection(
            rejected,
            rejectedBody,
            svc,
            $"The max request body size is {LocalOnlyHost.MaxRequestBodyBytes} bytes.",
            "HC0012");

        using var followUp = await client.PostAsJsonAsync(
            new Uri(baseUri, "/graphql"),
            new { query = "{ overview { currency totalOutstandingPaise asOf source } }" });
        followUp.EnsureSuccessStatusCode();
        AssertHealthyOverviewBody(await followUp.Content.ReadAsStringAsync());
        Assert.Equal(1, svc.Invocations);
    }

    [Fact]
    public async Task KestrelLoopback_LocalOnlyHostEnforces413TransportLimitBeforeHandler_AndFollowUpSucceeds()
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["urls"] = "http://127.0.0.1:0",
        });
        LocalOnlyHost.Configure(builder);

        var handlerInvocations = 0;
        await using var app = builder.Build();
        app.MapPost("/synthetic-budget-check", async (HttpContext ctx) =>
        {
            using var reader = new StreamReader(ctx.Request.Body);
            await reader.ReadToEndAsync();
            Interlocked.Increment(ref handlerInvocations);
            return Results.Ok("ok");
        });

        await app.StartAsync();
        try
        {
            var address = Assert.Single(app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()!.Addresses);
            var baseUri = new Uri(address);
            Assert.Equal("127.0.0.1", baseUri.Host);

            using var client = new HttpClient();

            using var exactOkContent = new ByteArrayContent(new byte[LocalOnlyHost.MaxRequestBodyBytes]);
            using var exactOkResponse = await client.PostAsync(new Uri(baseUri, "/synthetic-budget-check"), exactOkContent);
            Assert.Equal(HttpStatusCode.OK, exactOkResponse.StatusCode);
            Assert.Equal(1, handlerInvocations);

            using var overContent = new ByteArrayContent(new byte[LocalOnlyHost.MaxRequestBodyBytes + 1]);
            using var overResponse = await client.PostAsync(new Uri(baseUri, "/synthetic-budget-check"), overContent);
            var overBody = await overResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, overResponse.StatusCode);
            Assert.Equal(1, handlerInvocations);
            Assert.DoesNotContain("StackTrace", overBody, StringComparison.OrdinalIgnoreCase);

            using var chunkedOver = new ChunkedUtf8Content(new byte[LocalOnlyHost.MaxRequestBodyBytes + 1]);
            using var chunkedResponse = await client.PostAsync(new Uri(baseUri, "/synthetic-budget-check"), chunkedOver);
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, chunkedResponse.StatusCode);
            Assert.Equal(1, handlerInvocations);

            using var followUpContent = new ByteArrayContent(new byte[64]);
            using var followUpResponse = await client.PostAsync(new Uri(baseUri, "/synthetic-budget-check"), followUpContent);
            Assert.Equal(HttpStatusCode.OK, followUpResponse.StatusCode);
            Assert.Equal(2, handlerInvocations);
        }
        finally
        {
            await app.StopAsync();
        }
    }

    [Fact]
    public async Task ProgramGraphQLServer_AlsoEnforcesMaxAllowedRequestSizeWithoutKestrel()
    {
        var svc = new CountingOverviewService();
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService>(svc);
                });
            });
        using var client = factory.CreateClient();

        var overBudget = BuildExactSizeOverviewPayload(LocalOnlyHost.MaxRequestBodyBytes + 1);
        using var content = new ByteArrayContent(overBudget);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };

        using var rejected = await client.PostAsync("/graphql", content);
        var rejectedBody = await rejected.Content.ReadAsStringAsync();

        AssertSafeOverBudgetGraphQLRejection(
            rejected,
            rejectedBody,
            svc,
            "Max GraphQL request size reached.",
            "HC0010");

        using var followUp = await client.PostAsJsonAsync(
            "/graphql",
            new { query = "{ overview { currency totalOutstandingPaise asOf source } }" });
        followUp.EnsureSuccessStatusCode();
        AssertHealthyOverviewBody(await followUp.Content.ReadAsStringAsync());
        Assert.Equal(1, svc.Invocations);
    }

    public void Dispose()
    {
        foreach (var item in _disposables)
        {
            item.Dispose();
        }
    }
}
