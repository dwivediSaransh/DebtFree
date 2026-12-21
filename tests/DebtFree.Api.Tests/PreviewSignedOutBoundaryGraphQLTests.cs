using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewSignedOutBoundaryGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_SIGNED_OUT_BOUNDARY_SENTINEL";

    private const string SignedOutBoundaryQuery = """
        query GetPreviewSignedOutBoundary {
          previewSignedOutBoundary {
            guestModeActive
            offlineReady
            storageKind
            zeroPersistence
            resetControlAvailable
            boundaryNotices {
              loginUnavailableMessage
              authFlowBlockedMessage
              storageLimitationMessage
              helpWiringNotice
              noCredentialStorageNotice
              resetNotice
              offlineReadyNotice
            }
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPreviewSignedOutBoundaryRead : IPreviewSignedOutBoundaryRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewSignedOutBoundary> GetPreviewSignedOutBoundary()
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewSignedOutBoundaryRead? overrideService = null,
        string? environmentName = null)
    {
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                if (!string.IsNullOrEmpty(environmentName))
                {
                    builder.UseEnvironment(environmentName);
                }

                builder.UseSetting("urls", "http://127.0.0.1:0");
                if (overrideService is not null)
                {
                    builder.ConfigureServices(services =>
                    {
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewSignedOutBoundaryRead));
                        if (descriptor is not null) services.Remove(descriptor);
                        services.AddSingleton(overrideService);
                    });
                }
            });

        factory.UseKestrel();
        _disposables.Add(factory);

        var client = factory.CreateClient();
        _disposables.Add(client);
        return (client, client.BaseAddress!);
    }

    private static async Task<(HttpResponseMessage Response, string RawBody, JsonDocument Document)> PostGraphQLAsync(
        HttpClient client,
        string query,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = JsonContent.Create(new { query })
        };
        configureRequest?.Invoke(request);

        var response = await client.SendAsync(request, cts.Token);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token);
        Assert.True((int)response.StatusCode < 500, $"Unexpected 5xx status {(int)response.StatusCode}: {rawBody}");
        Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Sentinel, rawBody, StringComparison.Ordinal);
        return (response, rawBody, JsonDocument.Parse(rawBody));
    }

    private static void AssertZeroCredentialTelemetryOrBankBrandExposure(string rawBody)
    {
        foreach (var token in PreviewContractConstants.ForbiddenCredentialTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        string[] extraTokens = ["refresh_token", "id_token", "client_secret", "Bearer ", "telemetryEnabled", "analyticsId"];
        foreach (var token in extraTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var brand in PreviewContractConstants.ForbiddenBankBrands)
        {
            Assert.DoesNotContain(brand, rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static void AssertSignedOutBoundaryPayload(JsonElement payload)
    {
        Assert.True(payload.GetProperty("guestModeActive").GetBoolean());
        Assert.True(payload.GetProperty("offlineReady").GetBoolean());
        Assert.Equal("memory_only", payload.GetProperty("storageKind").GetString());
        Assert.True(payload.GetProperty("zeroPersistence").GetBoolean());
        Assert.True(payload.GetProperty("resetControlAvailable").GetBoolean());

        var notices = payload.GetProperty("boundaryNotices");
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.LoginUnavailableMessage, notices.GetProperty("loginUnavailableMessage").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.AuthFlowBlockedMessage, notices.GetProperty("authFlowBlockedMessage").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.StorageLimitationMessage, notices.GetProperty("storageLimitationMessage").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.HelpWiringNotice, notices.GetProperty("helpWiringNotice").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.NoCredentialStorageNotice, notices.GetProperty("noCredentialStorageNotice").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.ResetNotice, notices.GetProperty("resetNotice").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.OfflineReadyNotice, notices.GetProperty("offlineReadyNotice").GetString());
    }

    [Fact]
    public async Task PreviewSignedOutBoundary_DefaultQuery_ReturnsTruthfulGuestBoundaryAndZeroPersistence()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SignedOutBoundaryQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
            Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryOrBankBrandExposure(rawBody);

            var payload = doc.RootElement.GetProperty("data").GetProperty("previewSignedOutBoundary");
            AssertSignedOutBoundaryPayload(payload);
        }
    }

    [Fact]
    public async Task PreviewSignedOutBoundary_MatchesAcceptedContractJsonExample()
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_LOCALES_AND_BOUNDARY_CONTRACT.json");
        Assert.True(File.Exists(contractPath), $"Contract file not found at {contractPath}");

        using var contractDoc = JsonDocument.Parse(File.ReadAllText(contractPath));
        var example = contractDoc.RootElement
            .GetProperty("previewSignedOutBoundary")
            .GetProperty("queryExample");

        var exampleQuery = example.GetProperty("query").GetString()!;
        var expected = example.GetProperty("expectedResponse").GetProperty("data").GetProperty("previewSignedOutBoundary");

        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, exampleQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryOrBankBrandExposure(rawBody);

            var actual = doc.RootElement.GetProperty("data").GetProperty("previewSignedOutBoundary");
            Assert.Equal(expected.GetProperty("guestModeActive").GetBoolean(), actual.GetProperty("guestModeActive").GetBoolean());
            Assert.Equal(expected.GetProperty("offlineReady").GetBoolean(), actual.GetProperty("offlineReady").GetBoolean());
            Assert.Equal(expected.GetProperty("storageKind").GetString(), actual.GetProperty("storageKind").GetString());
            Assert.Equal(expected.GetProperty("zeroPersistence").GetBoolean(), actual.GetProperty("zeroPersistence").GetBoolean());
            Assert.Equal(expected.GetProperty("resetControlAvailable").GetBoolean(), actual.GetProperty("resetControlAvailable").GetBoolean());

            var expectedNotices = expected.GetProperty("boundaryNotices");
            var actualNotices = actual.GetProperty("boundaryNotices");
            foreach (var prop in expectedNotices.EnumerateObject())
            {
                Assert.Equal(prop.Value.GetString(), actualNotices.GetProperty(prop.Name).GetString());
            }
        }
    }

    [Fact]
    public async Task PreviewSignedOutBoundary_HttpGet_ReturnsReadOnlyBoundaryWithoutSessionOrCorsHeaders()
    {
        var (client, _) = CreateLoopbackClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var query = Uri.EscapeDataString("{ previewSignedOutBoundary { guestModeActive offlineReady storageKind zeroPersistence resetControlAvailable boundaryNotices { resetNotice offlineReadyNotice } } }");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/graphql?query={query}");
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Authorization", "Bearer forged.jwt.value");

        using var response = await client.SendAsync(request, cts.Token);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
        AssertZeroCredentialTelemetryOrBankBrandExposure(rawBody);

        using var doc = JsonDocument.Parse(rawBody);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var payload = doc.RootElement.GetProperty("data").GetProperty("previewSignedOutBoundary");
        Assert.True(payload.GetProperty("guestModeActive").GetBoolean());
        Assert.True(payload.GetProperty("offlineReady").GetBoolean());
        Assert.Equal("memory_only", payload.GetProperty("storageKind").GetString());
        Assert.True(payload.GetProperty("zeroPersistence").GetBoolean());
        Assert.True(payload.GetProperty("resetControlAvailable").GetBoolean());
        var notices = payload.GetProperty("boundaryNotices");
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.ResetNotice, notices.GetProperty("resetNotice").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.SignedOutNotices.OfflineReadyNotice, notices.GetProperty("offlineReadyNotice").GetString());
    }

    [Fact]
    public async Task PreviewSignedOutBoundary_ForgedAuthTelemetryAndSessionHeaders_HaveZeroAuthTelemetryOrPersistenceSideEffects()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SignedOutBoundaryQuery, request =>
        {
            request.Headers.Add("Authorization", "Bearer forged.token.value");
            request.Headers.Add("Cookie", "session=forged-session; telemetry=enabled");
            request.Headers.Add("X-CSRF-Token", "forged-csrf");
            request.Headers.Add("x-app-slug", "debt-free");
            request.Headers.Add("x-client-platform", "mobile_app");
            request.Headers.Add("x-device-id", "forged-device");
        });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryOrBankBrandExposure(rawBody);

            var payload = doc.RootElement.GetProperty("data").GetProperty("previewSignedOutBoundary");
            AssertSignedOutBoundaryPayload(payload);
        }
    }

    [Theory]
    [InlineData("mutation { previewSignedOutBoundary { guestModeActive } }")]
    [InlineData("mutation { resetPreviewState { zeroPersistence } }")]
    [InlineData("subscription { previewSignedOutBoundary { guestModeActive } }")]
    [InlineData("{ previewSignedOutBoundary(userId: \"forged\") { guestModeActive } }")]
    [InlineData("{ previewSignedOutBoundary(persist: true) { zeroPersistence } }")]
    [InlineData("{ previewSignedOutBoundary(enableTelemetry: true) { offlineReady } }")]
    [InlineData("{ previewSignedOutBoundary { accessToken jwtToken refreshToken password secretKey } }")]
    [InlineData("{ previewSignedOutBoundary { session token telemetryEnabled osSecureStoreReady } }")]
    [InlineData("{ previewSignedOutBoundary { boundaryNotices { accessToken } } }")]
    public async Task PreviewSignedOutBoundary_DisallowedOperationsOrFields_RejectedWithZeroResolverInvocations(string rejectedQuery)
    {
        var service = new CountingThrowingPreviewSignedOutBoundaryRead();
        var (client, _) = CreateLoopbackClient(service);

        var (response, _, doc) = await PostGraphQLAsync(client, rejectedQuery);
        using (response)
        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
            Assert.Equal(0, service.Invocations);
        }
    }

    [Fact]
    public async Task PreviewSignedOutBoundary_ServiceFailure_RedactsInternalExceptionDetails()
    {
        var service = new CountingThrowingPreviewSignedOutBoundaryRead();
        var (client, _) = CreateLoopbackClient(service, "Production");

        var (response, rawBody, doc) = await PostGraphQLAsync(client, SignedOutBoundaryQuery);
        using (response)
        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            Assert.DoesNotContain(Sentinel, rawBody, StringComparison.Ordinal);
            Assert.DoesNotContain("InvalidOperationException", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, service.Invocations);
        }
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
