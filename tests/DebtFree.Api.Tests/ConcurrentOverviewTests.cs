using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class ConcurrentOverviewTests : IDisposable
{
    private const string FullOverviewQuery = "{ overview { currency totalOutstandingPaise asOf source } }";

    private static readonly string[] ForbiddenCorsAndCookieHeaders =
    [
        "Access-Control-Allow-Origin",
        "Access-Control-Allow-Credentials",
        "Access-Control-Allow-Methods",
        "Access-Control-Allow-Headers",
        "Access-Control-Expose-Headers",
        "Access-Control-Max-Age",
        "Set-Cookie"
    ];

    private static readonly string[] ForgedSensitiveValues =
    [
        "forged-secret-jwt",
        "forged-session-cookie",
        "forged-csrf-token",
        "forged-user-9001",
        "forged-tenant-9001",
        "forged-account-9001",
        "forged-principal-9001",
        "987654321",
        "attacker.example",
        "203.0.113.77",
        "\"USD\""
    ];

    private readonly List<IDisposable> _disposables = new();

    private sealed class TestOnlyMarkerOverviewService : IOverviewService
    {
        private readonly string _factoryMarker;
        private readonly CancellationToken _barrierCancellation;
        private Barrier? _barrier;
        private int _invocations;

        public TestOnlyMarkerOverviewService(
            string factoryMarker,
            Barrier? barrier = null,
            CancellationToken barrierCancellation = default)
        {
            _factoryMarker = factoryMarker;
            _barrier = barrier;
            _barrierCancellation = barrierCancellation;
        }

        public int Invocations => Volatile.Read(ref _invocations);

        public void DisableBarrier() => Interlocked.Exchange(ref _barrier, null);

        public Overview GetOverview()
        {
            var seq = Interlocked.Increment(ref _invocations);
            var activeBarrier = Volatile.Read(ref _barrier);
            if (activeBarrier is not null)
            {
                Assert.True(
                    activeBarrier.SignalAndWait(TimeSpan.FromSeconds(10), _barrierCancellation),
                    $"Concurrent test barrier timed out for marker '{_factoryMarker}'.");
            }

            return new("INR", null, null, $"{_factoryMarker}:{seq}");
        }
    }

    private sealed class TestOnlyGatedCancellationOverviewService : IOverviewService
    {
        private readonly string _marker;
        private readonly ManualResetEventSlim _firstEntered = new(false);
        private readonly ManualResetEventSlim _releaseFirst = new(false);
        private int _invocations;

        public TestOnlyGatedCancellationOverviewService(string marker)
        {
            _marker = marker;
        }

        public int Invocations => Volatile.Read(ref _invocations);

        public bool WaitForFirstEntry(TimeSpan timeout) => _firstEntered.Wait(timeout);

        public void ReleaseFirst() => _releaseFirst.Set();

        public Overview GetOverview()
        {
            var seq = Interlocked.Increment(ref _invocations);
            if (seq == 1)
            {
                _firstEntered.Set();
                _releaseFirst.Wait(TimeSpan.FromSeconds(5));
            }

            return new("INR", null, null, $"{_marker}:{seq}");
        }
    }

    private WebApplicationFactory<Program> CreateControlledFactory(IOverviewService service)
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton(service);
                });
            });
        _disposables.Add(factory);
        return factory;
    }

    private (WebApplicationFactory<Program> Factory, HttpClient Client, Uri BaseUri) CreateKestrelControlledFactory(
        IOverviewService service)
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("urls", "http://127.0.0.1:0");
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton(service);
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

        return (factory, client, uri);
    }

    private WebApplicationFactory<Program> CreateDefaultFactory()
    {
        var factory = new WebApplicationFactory<Program>();
        _disposables.Add(factory);
        return factory;
    }

    private static void AttachForgedMetadata(HttpRequestMessage request)
    {
        request.Headers.TryAddWithoutValidation("Origin", "https://attacker.example");
        request.Headers.TryAddWithoutValidation("Referer", "https://attacker.example/forged");
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer forged-secret-jwt");
        request.Headers.TryAddWithoutValidation(
            "Cookie",
            "__Host-debtfree_session=forged-session-cookie; debtfree_csrf=forged-csrf-token");
        request.Headers.TryAddWithoutValidation("X-CSRF-Token", "forged-csrf-token");
        request.Headers.TryAddWithoutValidation("x-app-slug", "other-app");
        request.Headers.TryAddWithoutValidation("x-client-platform", "mobile_app");
        request.Headers.TryAddWithoutValidation("x-device-id", "forged-device-9001");
        request.Headers.TryAddWithoutValidation("x-user-id", "forged-user-9001");
        request.Headers.TryAddWithoutValidation("x-tenant-id", "forged-tenant-9001");
        request.Headers.TryAddWithoutValidation("x-linked-account-id", "forged-account-9001");
        request.Headers.TryAddWithoutValidation("x-principal-id", "forged-principal-9001");
        request.Headers.TryAddWithoutValidation("x-total-outstanding-paise", "987654321");
        request.Headers.TryAddWithoutValidation("x-currency", "USD");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "203.0.113.77");
    }

    private static async Task<(HttpResponseMessage Response, string Body)> PostGraphQLAsync(
        HttpClient client,
        Uri requestUri,
        string query,
        string? operationName = null,
        object? variables = null,
        bool includeForgedHeaders = false,
        CancellationToken ct = default)
    {
        object payload = (operationName, variables) switch
        {
            (null, null) => new { query },
            (not null, null) => new { query, operationName },
            (null, not null) => new { query, variables },
            (not null, not null) => new { query, operationName, variables }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(payload)
        };
        if (includeForgedHeaders)
        {
            AttachForgedMetadata(request);
        }

        var response = await client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        return (response, body);
    }

    private static Task<T> RunDedicatedConcurrentTask<T>(Func<Task<T>> work) =>
        Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();

    private static void AssertNoCorsCookieOrForgedLeak(HttpResponseMessage response, string body)
    {
        var presentHeaders = response.Headers
            .Select(h => h.Key)
            .Concat(response.Content.Headers.Select(h => h.Key))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var forbiddenHeader in ForbiddenCorsAndCookieHeaders)
        {
            Assert.False(presentHeaders.Contains(forbiddenHeader), $"Unexpected response header: {forbiddenHeader}");
        }

        foreach (var forged in ForgedSensitiveValues)
        {
            Assert.DoesNotContain(forged, body, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertExactObjectKeys(JsonElement obj, params string[] expectedKeys)
    {
        Assert.Equal(JsonValueKind.Object, obj.ValueKind);
        var actual = obj.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var expected = expectedKeys.OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(expected, actual);
    }

    private static void AssertDefaultUnavailableOverview(string body)
    {
        Assert.DoesNotContain("test-only", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(body);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var data = doc.RootElement.GetProperty("data");
        AssertExactObjectKeys(data, "overview");
        var overview = data.GetProperty("overview");
        AssertExactObjectKeys(overview, "currency", "totalOutstandingPaise", "asOf", "source");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
    }

    [Fact]
    public async Task ConcurrentBarrierRequests_IsolateSelectionsAliasesVariablesForgedHeadersAndNegativeQueries()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var barrier = new Barrier(5);
        var service = new TestOnlyMarkerOverviewService("test-only-alpha", barrier, cts.Token);
        var factory = CreateControlledFactory(service);
        using var client = factory.CreateClient();
        var endpoint = new Uri("/graphql", UriKind.Relative);

        var t0 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            FullOverviewQuery,
            ct: cts.Token));
        var t1 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ alphaAlias: overview { currency source } }",
            ct: cts.Token));
        var t2 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "query OnlySource($skipCurrency: Boolean!) { betaAlias: overview { currency @skip(if: $skipCurrency) source } }",
            variables: new { skipCurrency = true },
            ct: cts.Token));
        var t3 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "query NamedOnlyCurrency { gammaAlias: overview { currency } }",
            operationName: "NamedOnlyCurrency",
            ct: cts.Token));
        var t4 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ forgedAlias: overview { currency totalOutstandingPaise asOf source } }",
            includeForgedHeaders: true,
            ct: cts.Token));
        var t5Negative = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ overview { currency doesNotExist } }",
            includeForgedHeaders: true,
            ct: cts.Token));

        await Task.WhenAll(t0, t1, t2, t3, t4, t5Negative);
        service.DisableBarrier();

        var (r0, b0) = await t0;
        var (r1, b1) = await t1;
        var (r2, b2) = await t2;
        var (r3, b3) = await t3;
        var (r4, b4) = await t4;
        var (r5, b5) = await t5Negative;

        using (r0)
        using (r1)
        using (r2)
        using (r3)
        using (r4)
        using (r5)
        {
            Assert.Equal(5, service.Invocations);

            Assert.Equal(HttpStatusCode.OK, r0.StatusCode);
            Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
            Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
            Assert.Equal(HttpStatusCode.OK, r3.StatusCode);
            Assert.Equal(HttpStatusCode.OK, r4.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, r5.StatusCode);

            AssertNoCorsCookieOrForgedLeak(r4, b4);
            AssertNoCorsCookieOrForgedLeak(r5, b5);

            var observedSources = new HashSet<string>(StringComparer.Ordinal);

            using (var doc0 = JsonDocument.Parse(b0))
            {
                Assert.False(doc0.RootElement.TryGetProperty("errors", out _));
                var data = doc0.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "overview");
                var overview = data.GetProperty("overview");
                AssertExactObjectKeys(overview, "currency", "totalOutstandingPaise", "asOf", "source");
                Assert.Equal("INR", overview.GetProperty("currency").GetString());
                Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
                Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
                var src = overview.GetProperty("source").GetString()!;
                Assert.StartsWith("test-only-alpha:", src, StringComparison.Ordinal);
                Assert.True(observedSources.Add(src));
            }

            using (var doc1 = JsonDocument.Parse(b1))
            {
                Assert.False(doc1.RootElement.TryGetProperty("errors", out _));
                var data = doc1.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "alphaAlias");
                var item = data.GetProperty("alphaAlias");
                AssertExactObjectKeys(item, "currency", "source");
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                var src = item.GetProperty("source").GetString()!;
                Assert.StartsWith("test-only-alpha:", src, StringComparison.Ordinal);
                Assert.True(observedSources.Add(src));
            }

            using (var doc2 = JsonDocument.Parse(b2))
            {
                Assert.False(doc2.RootElement.TryGetProperty("errors", out _));
                var data = doc2.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "betaAlias");
                var item = data.GetProperty("betaAlias");
                AssertExactObjectKeys(item, "source");
                var src = item.GetProperty("source").GetString()!;
                Assert.StartsWith("test-only-alpha:", src, StringComparison.Ordinal);
                Assert.True(observedSources.Add(src));
            }

            using (var doc3 = JsonDocument.Parse(b3))
            {
                Assert.False(doc3.RootElement.TryGetProperty("errors", out _));
                var data = doc3.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "gammaAlias");
                var item = data.GetProperty("gammaAlias");
                AssertExactObjectKeys(item, "currency");
                Assert.Equal("INR", item.GetProperty("currency").GetString());
            }

            using (var doc4 = JsonDocument.Parse(b4))
            {
                Assert.False(doc4.RootElement.TryGetProperty("errors", out _));
                var data = doc4.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "forgedAlias");
                var item = data.GetProperty("forgedAlias");
                AssertExactObjectKeys(item, "currency", "totalOutstandingPaise", "asOf", "source");
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                Assert.Equal(JsonValueKind.Null, item.GetProperty("totalOutstandingPaise").ValueKind);
                Assert.Equal(JsonValueKind.Null, item.GetProperty("asOf").ValueKind);
                var src = item.GetProperty("source").GetString()!;
                Assert.StartsWith("test-only-alpha:", src, StringComparison.Ordinal);
                Assert.True(observedSources.Add(src));
            }

            Assert.Equal(4, observedSources.Count);

            using (var doc5 = JsonDocument.Parse(b5))
            {
                Assert.False(doc5.RootElement.TryGetProperty("data", out _));
                Assert.True(doc5.RootElement.TryGetProperty("errors", out var errors));
                Assert.NotEmpty(errors.EnumerateArray());
                Assert.DoesNotContain("test-only-alpha", b5, StringComparison.OrdinalIgnoreCase);
            }
        }

        // Follow-up multi-alias request on the same factory preserves per-selection isolation.
        var (followResp, followBody) = await PostGraphQLAsync(
            client,
            endpoint,
            "{ first: overview { currency } second: overview { source } }",
            ct: cts.Token);
        using (followResp)
        {
            Assert.Equal(HttpStatusCode.OK, followResp.StatusCode);
            using var followDoc = JsonDocument.Parse(followBody);
            Assert.False(followDoc.RootElement.TryGetProperty("errors", out _));
            var data = followDoc.RootElement.GetProperty("data");
            AssertExactObjectKeys(data, "first", "second");
            AssertExactObjectKeys(data.GetProperty("first"), "currency");
            Assert.Equal("INR", data.GetProperty("first").GetProperty("currency").GetString());
            AssertExactObjectKeys(data.GetProperty("second"), "source");
            Assert.StartsWith("test-only-alpha:", data.GetProperty("second").GetProperty("source").GetString(), StringComparison.Ordinal);
            Assert.Equal(7, service.Invocations);
        }
    }

    [Fact]
    public async Task ScopedMarkerFactoriesAndDefaultFactory_HaveNoSharedMutableMarkerLeaks()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var sharedBarrier = new Barrier(4);

        var serviceA = new TestOnlyMarkerOverviewService("test-only-factory-a", sharedBarrier, cts.Token);
        var serviceB = new TestOnlyMarkerOverviewService("test-only-factory-b", sharedBarrier, cts.Token);

        var factoryA = CreateControlledFactory(serviceA);
        var factoryB = CreateControlledFactory(serviceB);
        var defaultFactory = CreateDefaultFactory();

        using var clientA = factoryA.CreateClient();
        using var clientB = factoryB.CreateClient();
        using var defaultClient = defaultFactory.CreateClient();
        var endpoint = new Uri("/graphql", UriKind.Relative);

        var a1Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(clientA, endpoint, FullOverviewQuery, includeForgedHeaders: true, ct: cts.Token));
        var a2Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(clientA, endpoint, "{ overview { source } }", ct: cts.Token));
        var b1Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(clientB, endpoint, FullOverviewQuery, includeForgedHeaders: true, ct: cts.Token));
        var b2Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(clientB, endpoint, "{ overview { source } }", ct: cts.Token));
        var d1Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(defaultClient, endpoint, FullOverviewQuery, includeForgedHeaders: true, ct: cts.Token));
        var d2Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(defaultClient, endpoint, FullOverviewQuery, ct: cts.Token));

        await Task.WhenAll(a1Task, a2Task, b1Task, b2Task, d1Task, d2Task);
        serviceA.DisableBarrier();
        serviceB.DisableBarrier();

        var aResponses = new[] { await a1Task, await a2Task };
        var bResponses = new[] { await b1Task, await b2Task };
        var dResponses = new[] { await d1Task, await d2Task };

        foreach (var (resp, body) in aResponses)
        {
            using (resp)
            {
                Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                AssertNoCorsCookieOrForgedLeak(resp, body);
                Assert.Contains("test-only-factory-a:", body, StringComparison.Ordinal);
                Assert.DoesNotContain("test-only-factory-b", body, StringComparison.Ordinal);
                Assert.DoesNotContain("unavailable", body, StringComparison.Ordinal);
            }
        }

        foreach (var (resp, body) in bResponses)
        {
            using (resp)
            {
                Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                AssertNoCorsCookieOrForgedLeak(resp, body);
                Assert.Contains("test-only-factory-b:", body, StringComparison.Ordinal);
                Assert.DoesNotContain("test-only-factory-a", body, StringComparison.Ordinal);
                Assert.DoesNotContain("unavailable", body, StringComparison.Ordinal);
            }
        }

        foreach (var (resp, body) in dResponses)
        {
            using (resp)
            {
                Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                AssertNoCorsCookieOrForgedLeak(resp, body);
                AssertDefaultUnavailableOverview(body);
            }
        }

        // Dispose marker factories and verify default service and default HTTP factory still return fresh unavailable/null overviews.
        factoryA.Dispose();
        factoryB.Dispose();

        var (laterResp, laterBody) = await PostGraphQLAsync(defaultClient, endpoint, FullOverviewQuery, includeForgedHeaders: true, ct: cts.Token);
        using (laterResp)
        {
            Assert.Equal(HttpStatusCode.OK, laterResp.StatusCode);
            AssertNoCorsCookieOrForgedLeak(laterResp, laterBody);
            AssertDefaultUnavailableOverview(laterBody);
        }

        var directDefault = new SyntheticOverviewService();
        var firstDirect = directDefault.GetOverview();
        var secondDirect = directDefault.GetOverview();
        Assert.False(ReferenceEquals(firstDirect, secondDirect));
        Assert.Equal(new Overview("INR", null, null, "unavailable"), firstDirect);
        Assert.Equal(new Overview("INR", null, null, "unavailable"), secondDirect);
    }

    [Fact]
    public async Task ConcurrentMultiAliasNamedOperationsAndMalformedRequests_RemainStrictlyIsolated()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var service = new TestOnlyMarkerOverviewService("test-only-ops");
        var factory = CreateControlledFactory(service);
        using var client = factory.CreateClient();
        var endpoint = new Uri("/graphql", UriKind.Relative);

        const string twoOpDoc =
            "query OpAsOf { asOfView: overview { asOf } } " +
            "query OpCurrency { currencyView: overview { currency source } }";

        var multiAliasTask = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ first: overview { currency } second: overview { totalOutstandingPaise source } }",
            ct: cts.Token));
        var op1Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            twoOpDoc,
            operationName: "OpAsOf",
            ct: cts.Token));
        var op2Task = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            twoOpDoc,
            operationName: "OpCurrency",
            ct: cts.Token));
        var missingOpTask = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            twoOpDoc,
            ct: cts.Token));
        var malformedTask = RunDedicatedConcurrentTask(async () =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent("{\"query\":\"{ overview {\"}", Encoding.UTF8, "application/json")
            };
            AttachForgedMetadata(req);
            var resp = await client.SendAsync(req, cts.Token);
            var body = await resp.Content.ReadAsStringAsync(cts.Token);
            return (resp, body);
        });

        await Task.WhenAll(multiAliasTask, op1Task, op2Task, missingOpTask, malformedTask);

        var (multiResp, multiBody) = await multiAliasTask;
        var (op1Resp, op1Body) = await op1Task;
        var (op2Resp, op2Body) = await op2Task;
        var (missingResp, missingBody) = await missingOpTask;
        var (malformedResp, malformedBody) = await malformedTask;

        using (multiResp)
        using (op1Resp)
        using (op2Resp)
        using (missingResp)
        using (malformedResp)
        {
            Assert.Equal(4, service.Invocations);

            Assert.Equal(HttpStatusCode.OK, multiResp.StatusCode);
            using (var doc = JsonDocument.Parse(multiBody))
            {
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));
                var data = doc.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "first", "second");
                AssertExactObjectKeys(data.GetProperty("first"), "currency");
                Assert.Equal("INR", data.GetProperty("first").GetProperty("currency").GetString());
                AssertExactObjectKeys(data.GetProperty("second"), "totalOutstandingPaise", "source");
                Assert.Equal(JsonValueKind.Null, data.GetProperty("second").GetProperty("totalOutstandingPaise").ValueKind);
                Assert.StartsWith("test-only-ops:", data.GetProperty("second").GetProperty("source").GetString(), StringComparison.Ordinal);
            }

            Assert.Equal(HttpStatusCode.OK, op1Resp.StatusCode);
            using (var doc = JsonDocument.Parse(op1Body))
            {
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));
                var data = doc.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "asOfView");
                AssertExactObjectKeys(data.GetProperty("asOfView"), "asOf");
                Assert.Equal(JsonValueKind.Null, data.GetProperty("asOfView").GetProperty("asOf").ValueKind);
            }

            Assert.Equal(HttpStatusCode.OK, op2Resp.StatusCode);
            using (var doc = JsonDocument.Parse(op2Body))
            {
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));
                var data = doc.RootElement.GetProperty("data");
                AssertExactObjectKeys(data, "currencyView");
                AssertExactObjectKeys(data.GetProperty("currencyView"), "currency", "source");
                Assert.Equal("INR", data.GetProperty("currencyView").GetProperty("currency").GetString());
                Assert.StartsWith("test-only-ops:", data.GetProperty("currencyView").GetProperty("source").GetString(), StringComparison.Ordinal);
            }

            Assert.Equal(HttpStatusCode.BadRequest, missingResp.StatusCode);
            using (var doc = JsonDocument.Parse(missingBody))
            {
                Assert.False(doc.RootElement.TryGetProperty("data", out _));
                Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
                Assert.NotEmpty(errors.EnumerateArray());
            }

            Assert.Equal(HttpStatusCode.BadRequest, malformedResp.StatusCode);
            AssertNoCorsCookieOrForgedLeak(malformedResp, malformedBody);
            using (var doc = JsonDocument.Parse(malformedBody))
            {
                Assert.False(doc.RootElement.TryGetProperty("data", out _));
                Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
                Assert.NotEmpty(errors.EnumerateArray());
            }
        }
    }

    [Fact]
    public async Task CancelledInFlightRequest_DoesNotPoisonSubsequentHealthyRequests()
    {
        using var outerTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var gatedService = new TestOnlyGatedCancellationOverviewService("test-only-cancel");
        var factory = CreateControlledFactory(gatedService);
        using var client = factory.CreateClient();
        var endpoint = new Uri("/graphql", UriKind.Relative);

        using var cancelledRequestCts = CancellationTokenSource.CreateLinkedTokenSource(outerTimeout.Token);

        var gatedTask = RunDedicatedConcurrentTask(async () =>
        {
            try
            {
                var (resp, _) = await PostGraphQLAsync(client, endpoint, FullOverviewQuery, ct: cancelledRequestCts.Token);
                resp.Dispose();
                return false;
            }
            catch (OperationCanceledException)
            {
                return true;
            }
        });

        try
        {
            Assert.True(gatedService.WaitForFirstEntry(TimeSpan.FromSeconds(5)));
            cancelledRequestCts.Cancel();
            Assert.True(await gatedTask);
        }
        finally
        {
            gatedService.ReleaseFirst();
        }

        // Healthy follow-up after cancellation completes cleanly without residual state.
        var (followResp, followBody) = await PostGraphQLAsync(client, endpoint, FullOverviewQuery, includeForgedHeaders: true, ct: outerTimeout.Token);
        using (followResp)
        {
            Assert.Equal(HttpStatusCode.OK, followResp.StatusCode);
            AssertNoCorsCookieOrForgedLeak(followResp, followBody);
            using var doc = JsonDocument.Parse(followBody);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var overview = doc.RootElement.GetProperty("data").GetProperty("overview");
            AssertExactObjectKeys(overview, "currency", "totalOutstandingPaise", "asOf", "source");
            Assert.Equal("INR", overview.GetProperty("currency").GetString());
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
            Assert.Equal("test-only-cancel:2", overview.GetProperty("source").GetString());
        }
    }

    [Fact]
    public async Task KestrelNumericLoopback_ConcurrentBarrierRequests_IsolateResponsesAndPreserveDefaultService()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var barrier = new Barrier(3);
        var markerService = new TestOnlyMarkerOverviewService("test-only-kestrel", barrier, cts.Token);
        var (_, client, baseUri) = CreateKestrelControlledFactory(markerService);
        var endpoint = new Uri(baseUri, "/graphql");

        var t0 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            FullOverviewQuery,
            includeForgedHeaders: true,
            ct: cts.Token));
        var t1 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ k1: overview { currency source } }",
            ct: cts.Token));
        var t2 = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ k2: overview { source } }",
            ct: cts.Token));
        var tNegative = RunDedicatedConcurrentTask(() => PostGraphQLAsync(
            client,
            endpoint,
            "{ overview { doesNotExist } }",
            includeForgedHeaders: true,
            ct: cts.Token));

        await Task.WhenAll(t0, t1, t2, tNegative);
        markerService.DisableBarrier();

        var (r0, b0) = await t0;
        var (r1, b1) = await t1;
        var (r2, b2) = await t2;
        var (rNeg, bNeg) = await tNegative;

        using (r0)
        using (r1)
        using (r2)
        using (rNeg)
        {
            Assert.Equal(3, markerService.Invocations);
            Assert.Equal(HttpStatusCode.OK, r0.StatusCode);
            Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
            Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, rNeg.StatusCode);

            AssertNoCorsCookieOrForgedLeak(r0, b0);
            AssertNoCorsCookieOrForgedLeak(rNeg, bNeg);

            var sources = new HashSet<string>(StringComparer.Ordinal);
            using (var doc0 = JsonDocument.Parse(b0))
            {
                var overview = doc0.RootElement.GetProperty("data").GetProperty("overview");
                AssertExactObjectKeys(overview, "currency", "totalOutstandingPaise", "asOf", "source");
                Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
                Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
                Assert.True(sources.Add(overview.GetProperty("source").GetString()!));
            }

            using (var doc1 = JsonDocument.Parse(b1))
            {
                var k1 = doc1.RootElement.GetProperty("data").GetProperty("k1");
                AssertExactObjectKeys(k1, "currency", "source");
                Assert.True(sources.Add(k1.GetProperty("source").GetString()!));
            }

            using (var doc2 = JsonDocument.Parse(b2))
            {
                var k2 = doc2.RootElement.GetProperty("data").GetProperty("k2");
                AssertExactObjectKeys(k2, "source");
                Assert.True(sources.Add(k2.GetProperty("source").GetString()!));
            }

            Assert.Equal(3, sources.Count);
            Assert.All(sources, s => Assert.StartsWith("test-only-kestrel:", s, StringComparison.Ordinal));
        }

        // Default factory on real Kestrel numeric loopback still returns unavailable/null overview.
        using var defaultFactory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("urls", "http://127.0.0.1:0"));
        defaultFactory.UseKestrel();
        using var defaultClient = defaultFactory.CreateClient();
        var defaultUri = new Uri(Assert.Single(defaultFactory.Services
            .GetRequiredService<IServer>()
            .Features
            .Get<IServerAddressesFeature>()!.Addresses));
        Assert.Equal("127.0.0.1", defaultUri.Host);

        var (defResp, defBody) = await PostGraphQLAsync(
            defaultClient,
            new Uri(defaultUri, "/graphql"),
            FullOverviewQuery,
            includeForgedHeaders: true,
            ct: cts.Token);
        using (defResp)
        {
            Assert.Equal(HttpStatusCode.OK, defResp.StatusCode);
            AssertNoCorsCookieOrForgedLeak(defResp, defBody);
            AssertDefaultUnavailableOverview(defBody);
        }
    }

    public void Dispose()
    {
        foreach (var item in _disposables)
        {
            item.Dispose();
        }
    }
}
