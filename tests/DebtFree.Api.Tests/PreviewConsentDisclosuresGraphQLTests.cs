using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewConsentDisclosuresGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_CONSENT_DISCLOSURES_SENTINEL";

    private const string DisclosuresQuery = """
        query GetPreviewConsentDisclosures($category: String) {
          previewConsentDisclosures(category: $category) {
            categories {
              category
              label
              subtitle
              defaultState
              isNonBlocking
              storageScope
              notice
              actionLabel
              accessibilityLabel
            }
            boundaryNotices {
              toggleDoesNotImplyBankPermission
              decliningNeverBlocksBrowsing
              noTelemetryActivated
              defaultOffExplanation
              withdrawalClearsLocalIntentOnly
              actionBlockedConsentOff
            }
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPreviewConsentDisclosuresRead : IPreviewConsentDisclosuresRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewConsentDisclosures> GetPreviewConsentDisclosures(string? category = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewConsentDisclosuresRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewConsentDisclosuresRead));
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
        object? variables = null,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        object payload = variables is null ? new { query } : new { query, variables };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = JsonContent.Create(payload)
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

    private static void AssertBoundaryNoticesMatchContract(JsonElement notices)
    {
        Assert.Equal(
            PreviewAccountConsentConstants.ConsentBoundary.ToggleDoesNotImplyBankPermission,
            notices.GetProperty("toggleDoesNotImplyBankPermission").GetString());
        Assert.Equal(
            PreviewAccountConsentConstants.ConsentBoundary.DecliningNeverBlocksBrowsing,
            notices.GetProperty("decliningNeverBlocksBrowsing").GetString());
        Assert.Equal(
            PreviewAccountConsentConstants.ConsentBoundary.NoTelemetryActivated,
            notices.GetProperty("noTelemetryActivated").GetString());
        Assert.Equal(
            PreviewAccountConsentConstants.ConsentBoundary.DefaultOffExplanation,
            notices.GetProperty("defaultOffExplanation").GetString());
        Assert.Equal(
            PreviewAccountConsentConstants.ConsentBoundary.WithdrawalClearsLocalIntentOnly,
            notices.GetProperty("withdrawalClearsLocalIntentOnly").GetString());
        Assert.Equal(
            PreviewAccountConsentConstants.ConsentBoundary.ActionBlockedConsentOff,
            notices.GetProperty("actionBlockedConsentOff").GetString());

        Assert.Contains("never blocks", notices.GetProperty("decliningNeverBlocksBrowsing").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no analytics, marketing, or external financial providers are activated", notices.GetProperty("noTelemetryActivated").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("default to Off", notices.GetProperty("defaultOffExplanation").GetString()!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PreviewConsentDisclosures_DefaultUnfilteredQuery_ReturnsAllDefaultOffNonBlockingCategoriesAndNotices()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, DisclosuresQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var disclosures = doc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures");
            var categories = disclosures.GetProperty("categories").EnumerateArray().ToList();
            Assert.Equal(3, categories.Count);

            Assert.Equal(
                ["analytics", "marketing", "externalFinance"],
                categories.Select(c => c.GetProperty("category").GetString()!).ToArray());

            foreach (var item in categories)
            {
                Assert.False(item.GetProperty("defaultState").GetBoolean());
                Assert.True(item.GetProperty("isNonBlocking").GetBoolean());
                Assert.Equal("memory_only", item.GetProperty("storageScope").GetString());
                Assert.Contains("local memory only", item.GetProperty("notice").GetString()!, StringComparison.OrdinalIgnoreCase);
            }

            Assert.Equal(PreviewAccountConsentConstants.AnalyticsCategory.Label, categories[0].GetProperty("label").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AnalyticsCategory.Subtitle, categories[0].GetProperty("subtitle").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AnalyticsCategory.ActionLabel, categories[0].GetProperty("actionLabel").GetString());
            Assert.Equal(PreviewAccountConsentConstants.AnalyticsCategory.AccessibilityLabel, categories[0].GetProperty("accessibilityLabel").GetString());

            Assert.Equal(PreviewAccountConsentConstants.MarketingCategory.Label, categories[1].GetProperty("label").GetString());
            Assert.Equal(PreviewAccountConsentConstants.MarketingCategory.Subtitle, categories[1].GetProperty("subtitle").GetString());
            Assert.Equal(PreviewAccountConsentConstants.MarketingCategory.ActionLabel, categories[1].GetProperty("actionLabel").GetString());
            Assert.Equal(PreviewAccountConsentConstants.MarketingCategory.AccessibilityLabel, categories[1].GetProperty("accessibilityLabel").GetString());

            Assert.Equal(PreviewAccountConsentConstants.ExternalFinanceCategory.Label, categories[2].GetProperty("label").GetString());
            Assert.Equal(PreviewAccountConsentConstants.ExternalFinanceCategory.Subtitle, categories[2].GetProperty("subtitle").GetString());
            Assert.Equal(PreviewAccountConsentConstants.ExternalFinanceCategory.ActionLabel, categories[2].GetProperty("actionLabel").GetString());
            Assert.Equal(PreviewAccountConsentConstants.ExternalFinanceCategory.AccessibilityLabel, categories[2].GetProperty("accessibilityLabel").GetString());

            AssertBoundaryNoticesMatchContract(disclosures.GetProperty("boundaryNotices"));
        }
    }

    [Fact]
    public async Task PreviewConsentDisclosures_MatchesAcceptedContractJsonExample()
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_ACCOUNT_AND_CONSENT_CONTRACT.json");
        Assert.True(File.Exists(contractPath), $"Contract file not found at {contractPath}");

        using var contractDoc = JsonDocument.Parse(File.ReadAllText(contractPath));
        var example = contractDoc.RootElement
            .GetProperty("queryExamples")
            .EnumerateArray()
            .Single(e => e.GetProperty("name").GetString() == "previewConsentDisclosuresQuery");

        var exampleQuery = example.GetProperty("query").GetString()!;
        var expected = example.GetProperty("expectedResponse").GetProperty("data").GetProperty("previewConsentDisclosures");

        var (client, _) = CreateLoopbackClient();
        var (response, _, doc) = await PostGraphQLAsync(client, exampleQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var actual = doc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures");

            var expectedCategories = expected.GetProperty("categories").EnumerateArray().ToList();
            var actualCategories = actual.GetProperty("categories").EnumerateArray().ToList();
            Assert.Equal(expectedCategories.Count, actualCategories.Count);

            for (var i = 0; i < expectedCategories.Count; i++)
            {
                foreach (var prop in expectedCategories[i].EnumerateObject())
                {
                    Assert.Equal(prop.Value.ToString(), actualCategories[i].GetProperty(prop.Name).ToString());
                }
            }

            var expectedNotices = expected.GetProperty("boundaryNotices");
            var actualNotices = actual.GetProperty("boundaryNotices");
            foreach (var prop in expectedNotices.EnumerateObject())
            {
                Assert.Equal(prop.Value.GetString(), actualNotices.GetProperty(prop.Name).GetString());
            }
        }
    }

    [Theory]
    [InlineData("analytics", "Analytics Preview", "Queue Analytics Preview Intent", "Toggle analytics preview consent", "No telemetry or analytics providers are activated")]
    [InlineData("marketing", "Marketing Preview", "Queue Marketing Preview Intent", "Toggle marketing preview consent", "No third-party marketing services are activated")]
    [InlineData("externalFinance", "External Finance Preview", "Queue External Finance Preview Intent", "Toggle external finance preview consent", "Toggling does not imply bank or account permission")]
    public async Task PreviewConsentDisclosures_ValidCategoryFilter_ReturnsSingleMatchingDefaultOffDisclosure(
        string category,
        string expectedLabel,
        string expectedActionLabel,
        string expectedAccessibilityLabel,
        string expectedSubtitleSnippet)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, DisclosuresQuery, new { category });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var disclosures = doc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures");
            var item = Assert.Single(disclosures.GetProperty("categories").EnumerateArray());

            Assert.Equal(category, item.GetProperty("category").GetString());
            Assert.Equal(expectedLabel, item.GetProperty("label").GetString());
            Assert.Contains(expectedSubtitleSnippet, item.GetProperty("subtitle").GetString()!, StringComparison.Ordinal);
            Assert.False(item.GetProperty("defaultState").GetBoolean());
            Assert.True(item.GetProperty("isNonBlocking").GetBoolean());
            Assert.Equal("memory_only", item.GetProperty("storageScope").GetString());
            Assert.Equal(expectedActionLabel, item.GetProperty("actionLabel").GetString());
            Assert.Equal(expectedAccessibilityLabel, item.GetProperty("accessibilityLabel").GetString());

            AssertBoundaryNoticesMatchContract(disclosures.GetProperty("boundaryNotices"));
        }
    }

    [Theory]
    [InlineData("", "INVALID_CONSENT_CATEGORY")]
    [InlineData("   ", "INVALID_CONSENT_CATEGORY")]
    [InlineData("telemetry", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("creditScore", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("Analytics", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("MARKETING", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("ExternalFinance", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("Exception", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("analytics;DROP TABLE", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("<script>alert(1)</script>", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("analytics evil", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("external/finance", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("hdfc", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("sbi", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("jwt_token", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("access_token", "FORBIDDEN_CATEGORY_VALUE")]
    public async Task PreviewConsentDisclosures_InvalidCategoryFilter_RejectsWithStructuredValidationError(
        string invalidCategory,
        string expectedCode)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, DisclosuresQuery, new { category = invalidCategory });

        using (response)
        using (doc)
        {
            Assert.False(response.Headers.Contains("Set-Cookie"));
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            Assert.Equal(expectedCode, error.GetProperty("extensions").GetProperty("code").GetString());
            Assert.Equal("category", error.GetProperty("extensions").GetProperty("field").GetString());
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
        }
    }

    [Fact]
    public async Task PreviewConsentDisclosures_HttpGet_ReturnsReadOnlyDisclosuresWithoutSessionOrCorsHeaders()
    {
        var (client, _) = CreateLoopbackClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var query = Uri.EscapeDataString("{ previewConsentDisclosures(category: \"analytics\") { categories { category defaultState isNonBlocking storageScope } boundaryNotices { noTelemetryActivated decliningNeverBlocksBrowsing } } }");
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
        var disclosures = doc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures");
        var category = Assert.Single(disclosures.GetProperty("categories").EnumerateArray());
        Assert.Equal("analytics", category.GetProperty("category").GetString());
        Assert.False(category.GetProperty("defaultState").GetBoolean());
        Assert.True(category.GetProperty("isNonBlocking").GetBoolean());
        Assert.Equal("memory_only", category.GetProperty("storageScope").GetString());
    }

    [Fact]
    public async Task PreviewConsentDisclosures_ForgedAuthAndTelemetryHeaders_NeverActivateStorageOrTelemetry()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, DisclosuresQuery, configureRequest: request =>
        {
            request.Headers.Add("Authorization", "Bearer forged.token.value");
            request.Headers.Add("Cookie", "session=forged-session; consent=analytics:true");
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

            var disclosures = doc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures");
            foreach (var item in disclosures.GetProperty("categories").EnumerateArray())
            {
                Assert.False(item.GetProperty("defaultState").GetBoolean());
                Assert.True(item.GetProperty("isNonBlocking").GetBoolean());
                Assert.Equal("memory_only", item.GetProperty("storageScope").GetString());
            }

            AssertBoundaryNoticesMatchContract(disclosures.GetProperty("boundaryNotices"));
        }
    }

    [Theory]
    [InlineData("mutation { previewConsentDisclosures { categories { category } } }")]
    [InlineData("mutation { setConsent(category: \"analytics\", enabled: true) { defaultState } }")]
    [InlineData("subscription { previewConsentDisclosures { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures(userId: \"forged\") { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures(enableTelemetry: true) { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures { accessToken jwtToken refreshToken password secretKey } }")]
    [InlineData("{ previewConsentDisclosures { boundaryNotices { accessToken } } }")]
    [InlineData("{ previewConsentDisclosures { categories { apiKey } } }")]
    public async Task PreviewConsentDisclosures_DisallowedOperationsOrFields_RejectedWithZeroResolverInvocations(string rejectedQuery)
    {
        var service = new CountingThrowingPreviewConsentDisclosuresRead();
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
    public async Task PreviewConsentDisclosures_ServiceFailure_RedactsInternalExceptionDetails()
    {
        var service = new CountingThrowingPreviewConsentDisclosuresRead();
        var (client, _) = CreateLoopbackClient(service, "Production");

        var (response, rawBody, doc) = await PostGraphQLAsync(client, DisclosuresQuery);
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
