using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewAccountCapabilitiesGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_ACCOUNT_CAPABILITIES_SENTINEL";

    private const string CapabilitiesQuery = """
        query GetPreviewAccountCapabilities {
          previewAccountCapabilities {
            sessionStatus
            canSignIn
            authFlowAvailable
            storageKind
            pkceReady
            osSecureStoreReady
            pendingWiring
            boundaryNotices {
              panelTitle
              statusLabel
              sessionLabel
              loginUnavailableMessage
              authFlowBlockedMessage
              storageLimitationMessage
              helpWiringNotice
              noCredentialStorageNotice
            }
            sessionExpiryNotices {
              bannerTitle
              statusLabel
              expiryMessage
              noRevocationClaim
              staleAsyncGuard
              helpExpiryNotice
            }
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPreviewAccountCapabilitiesRead : IPreviewAccountCapabilitiesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewAccountCapabilities> GetPreviewAccountCapabilities()
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewAccountCapabilitiesRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewAccountCapabilitiesRead));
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

    private static void AssertZeroCredentialAndBankBrandExposure(string rawBody)
    {
        foreach (var token in PreviewContractConstants.ForbiddenCredentialTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        string[] extraCredentialTokens = ["refresh_token", "id_token", "client_secret", "Bearer "];
        foreach (var token in extraCredentialTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var brand in PreviewContractConstants.ForbiddenBankBrands)
        {
            Assert.DoesNotContain(brand, rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task PreviewAccountCapabilities_DefaultQuery_ReturnsTruthfulSignedOutStateAndContractParity()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, CapabilitiesQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var capabilities = doc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities");
            Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetString());
            Assert.False(capabilities.GetProperty("canSignIn").GetBoolean());
            Assert.False(capabilities.GetProperty("authFlowAvailable").GetBoolean());
            Assert.Equal("memory_only", capabilities.GetProperty("storageKind").GetString());
            Assert.False(capabilities.GetProperty("pkceReady").GetBoolean());
            Assert.False(capabilities.GetProperty("osSecureStoreReady").GetBoolean());
            Assert.True(capabilities.GetProperty("pendingWiring").GetBoolean());

            var notices = capabilities.GetProperty("boundaryNotices");
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.PanelTitle, notices.GetProperty("panelTitle").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.StatusLabel, notices.GetProperty("statusLabel").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.SessionLabel, notices.GetProperty("sessionLabel").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.LoginUnavailableMessage, notices.GetProperty("loginUnavailableMessage").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.AuthFlowBlockedMessage, notices.GetProperty("authFlowBlockedMessage").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.StorageLimitationMessage, notices.GetProperty("storageLimitationMessage").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.HelpWiringNotice, notices.GetProperty("helpWiringNotice").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AccountBoundary.NoCredentialStorageNotice, notices.GetProperty("noCredentialStorageNotice").GetString());

            var expiry = capabilities.GetProperty("sessionExpiryNotices");
            Assert.Equal(PreviewAccountConsentConstants.SessionExpiry.BannerTitle, expiry.GetProperty("bannerTitle").GetString());
            Assert.Equal(PreviewAccountConsentConstants.SessionExpiry.StatusLabel, expiry.GetProperty("statusLabel").GetString());
            Assert.Equal(PreviewAccountConsentConstants.SessionExpiry.ExpiryMessage, expiry.GetProperty("expiryMessage").GetString());
            Assert.Equal(PreviewAccountConsentConstants.SessionExpiry.NoRevocationClaim, expiry.GetProperty("noRevocationClaim").GetString());
            Assert.Equal(PreviewAccountConsentConstants.SessionExpiry.StaleAsyncGuard, expiry.GetProperty("staleAsyncGuard").GetString());
            Assert.Equal(PreviewAccountConsentConstants.SessionExpiry.HelpExpiryNotice, expiry.GetProperty("helpExpiryNotice").GetString());
        }
    }

    [Fact]
    public async Task PreviewAccountCapabilities_MatchesAcceptedContractJsonExample()
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_ACCOUNT_AND_CONSENT_CONTRACT.json");
        Assert.True(File.Exists(contractPath), $"Contract file not found at {contractPath}");

        using var contractDoc = JsonDocument.Parse(File.ReadAllText(contractPath));
        var example = contractDoc.RootElement
            .GetProperty("queryExamples")
            .EnumerateArray()
            .Single(e => e.GetProperty("name").GetString() == "previewAccountCapabilitiesQuery");

        var exampleQuery = example.GetProperty("query").GetString()!;
        var expected = example.GetProperty("expectedResponse").GetProperty("data").GetProperty("previewAccountCapabilities");

        var (client, _) = CreateLoopbackClient();
        var (response, _, doc) = await PostGraphQLAsync(client, exampleQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var actual = doc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities");

            Assert.Equal(expected.GetProperty("sessionStatus").GetString(), actual.GetProperty("sessionStatus").GetString());
            Assert.Equal(expected.GetProperty("canSignIn").GetBoolean(), actual.GetProperty("canSignIn").GetBoolean());
            Assert.Equal(expected.GetProperty("authFlowAvailable").GetBoolean(), actual.GetProperty("authFlowAvailable").GetBoolean());
            Assert.Equal(expected.GetProperty("storageKind").GetString(), actual.GetProperty("storageKind").GetString());
            Assert.Equal(expected.GetProperty("pkceReady").GetBoolean(), actual.GetProperty("pkceReady").GetBoolean());
            Assert.Equal(expected.GetProperty("osSecureStoreReady").GetBoolean(), actual.GetProperty("osSecureStoreReady").GetBoolean());
            Assert.Equal(expected.GetProperty("pendingWiring").GetBoolean(), actual.GetProperty("pendingWiring").GetBoolean());

            var expectedNotices = expected.GetProperty("boundaryNotices");
            var actualNotices = actual.GetProperty("boundaryNotices");
            foreach (var prop in expectedNotices.EnumerateObject())
            {
                Assert.Equal(prop.Value.GetString(), actualNotices.GetProperty(prop.Name).GetString());
            }
        }
    }

    [Fact]
    public async Task PreviewAccountCapabilities_HttpGet_ReturnsSignedOutCapabilitiesWithoutSessionHeaders()
    {
        var (client, _) = CreateLoopbackClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var query = Uri.EscapeDataString("{ previewAccountCapabilities { sessionStatus canSignIn authFlowAvailable storageKind pkceReady osSecureStoreReady pendingWiring } }");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/graphql?query={query}");
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Authorization", "Bearer forged.jwt.value");

        using var response = await client.SendAsync(request, cts.Token);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
        AssertZeroCredentialAndBankBrandExposure(rawBody);

        using var doc = JsonDocument.Parse(rawBody);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var capabilities = doc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities");
        Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetString());
        Assert.False(capabilities.GetProperty("canSignIn").GetBoolean());
        Assert.False(capabilities.GetProperty("authFlowAvailable").GetBoolean());
        Assert.Equal("memory_only", capabilities.GetProperty("storageKind").GetString());
        Assert.False(capabilities.GetProperty("pkceReady").GetBoolean());
        Assert.False(capabilities.GetProperty("osSecureStoreReady").GetBoolean());
        Assert.True(capabilities.GetProperty("pendingWiring").GetBoolean());
    }

    [Fact]
    public async Task PreviewAccountCapabilities_ForgedAuthAndDeviceHeaders_DoNotElevateSessionOrIssueTokens()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, CapabilitiesQuery, request =>
        {
            request.Headers.Add("Authorization", "Bearer forged.token.value");
            request.Headers.Add("Cookie", "session=forged-session; access_token=forged-access");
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
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var capabilities = doc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities");
            Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetString());
            Assert.False(capabilities.GetProperty("canSignIn").GetBoolean());
            Assert.False(capabilities.GetProperty("authFlowAvailable").GetBoolean());
            Assert.False(capabilities.GetProperty("pkceReady").GetBoolean());
            Assert.False(capabilities.GetProperty("osSecureStoreReady").GetBoolean());
            Assert.True(capabilities.GetProperty("pendingWiring").GetBoolean());
        }
    }

    [Theory]
    [InlineData("mutation { previewAccountCapabilities { sessionStatus } }")]
    [InlineData("mutation { signIn { token } }")]
    [InlineData("mutation { issueToken { accessToken } }")]
    [InlineData("subscription { previewAccountCapabilities { sessionStatus } }")]
    [InlineData("{ previewAccountCapabilities(userId: \"forged\") { canSignIn } }")]
    [InlineData("{ previewAccountCapabilities(token: \"forged\") { canSignIn } }")]
    [InlineData("{ previewAccountCapabilities { accessToken jwtToken refreshToken password secretKey } }")]
    [InlineData("{ previewAccountCapabilities { boundaryNotices { accessToken } } }")]
    public async Task PreviewAccountCapabilities_DisallowedOperationsOrFields_RejectedWithZeroResolverInvocations(string rejectedQuery)
    {
        var service = new CountingThrowingPreviewAccountCapabilitiesRead();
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
    public async Task PreviewAccountCapabilities_ServiceFailure_RedactsInternalExceptionDetails()
    {
        var service = new CountingThrowingPreviewAccountCapabilitiesRead();
        var (client, _) = CreateLoopbackClient(service, "Production");

        var (response, rawBody, doc) = await PostGraphQLAsync(client, CapabilitiesQuery);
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
