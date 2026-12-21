using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewSupportedLocalesGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_SUPPORTED_LOCALES_SENTINEL";

    private const string SupportedLocalesQuery = """
        query GetPreviewSupportedLocales($locale: String) {
          previewSupportedLocales(locale: $locale) {
            supportedLocales
            defaultLocale
            localeOptions {
              id
              label
              nativeLabel
              isDraftTranslation
              reviewStatus
              accessibilityLabel
            }
            localizedBoundaryCopy {
              locale
              nonRecommendationNotice
              syntheticPreviewNotice
              draftTranslationDisclaimer
              localePilotScopeNotice
            }
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPreviewSupportedLocalesRead : IPreviewSupportedLocalesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewSupportedLocales> GetPreviewSupportedLocales(string? locale = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewSupportedLocalesRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewSupportedLocalesRead));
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

    private static void AssertDefaultLocaleDeclarations(JsonElement payload)
    {
        var supportedLocales = payload.GetProperty("supportedLocales")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();
        Assert.Equal(["en-IN", "hi-IN", "mr-IN"], supportedLocales);
        Assert.Equal("en-IN", payload.GetProperty("defaultLocale").GetString());

        var options = payload.GetProperty("localeOptions").EnumerateArray().ToList();
        Assert.Equal(3, options.Count);

        Assert.Equal("en-IN", options[0].GetProperty("id").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.Label, options[0].GetProperty("label").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.NativeLabel, options[0].GetProperty("nativeLabel").GetString());
        Assert.False(options[0].GetProperty("isDraftTranslation").GetBoolean());
        Assert.Equal(PreviewLocaleBoundaryConstants.ReviewStatusCanonicalEnglish, options[0].GetProperty("reviewStatus").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.AccessibilityLabel, options[0].GetProperty("accessibilityLabel").GetString());

        Assert.Equal("hi-IN", options[1].GetProperty("id").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.Label, options[1].GetProperty("label").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.NativeLabel, options[1].GetProperty("nativeLabel").GetString());
        Assert.True(options[1].GetProperty("isDraftTranslation").GetBoolean());
        Assert.Equal(PreviewLocaleBoundaryConstants.ReviewStatusDraftPending, options[1].GetProperty("reviewStatus").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.AccessibilityLabel, options[1].GetProperty("accessibilityLabel").GetString());

        Assert.Equal("mr-IN", options[2].GetProperty("id").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.Label, options[2].GetProperty("label").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.NativeLabel, options[2].GetProperty("nativeLabel").GetString());
        Assert.True(options[2].GetProperty("isDraftTranslation").GetBoolean());
        Assert.Equal(PreviewLocaleBoundaryConstants.ReviewStatusDraftPending, options[2].GetProperty("reviewStatus").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.AccessibilityLabel, options[2].GetProperty("accessibilityLabel").GetString());
    }

    [Fact]
    public async Task PreviewSupportedLocales_DefaultUnfilteredQuery_ReturnsAllLocalesAndBoundaryCopy()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SupportedLocalesQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var payload = doc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");
            AssertDefaultLocaleDeclarations(payload);

            var copies = payload.GetProperty("localizedBoundaryCopy").EnumerateArray().ToList();
            Assert.Equal(3, copies.Count);

            Assert.Equal("en-IN", copies[0].GetProperty("locale").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.NonRecommendationNotice, copies[0].GetProperty("nonRecommendationNotice").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.SyntheticPreviewNotice, copies[0].GetProperty("syntheticPreviewNotice").GetString());
            Assert.Equal(JsonValueKind.Null, copies[0].GetProperty("draftTranslationDisclaimer").ValueKind);
            Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.LocalePilotScopeNotice, copies[0].GetProperty("localePilotScopeNotice").GetString());

            Assert.Equal("hi-IN", copies[1].GetProperty("locale").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.NonRecommendationNotice, copies[1].GetProperty("nonRecommendationNotice").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.SyntheticPreviewNotice, copies[1].GetProperty("syntheticPreviewNotice").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.DraftTranslationDisclaimer, copies[1].GetProperty("draftTranslationDisclaimer").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.HindiIndia.LocalePilotScopeNotice, copies[1].GetProperty("localePilotScopeNotice").GetString());

            Assert.Equal("mr-IN", copies[2].GetProperty("locale").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.NonRecommendationNotice, copies[2].GetProperty("nonRecommendationNotice").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.SyntheticPreviewNotice, copies[2].GetProperty("syntheticPreviewNotice").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.DraftTranslationDisclaimer, copies[2].GetProperty("draftTranslationDisclaimer").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.LocalePilotScopeNotice, copies[2].GetProperty("localePilotScopeNotice").GetString());
        }
    }

    [Fact]
    public async Task PreviewSupportedLocales_MatchesAcceptedContractJsonExample()
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_LOCALES_AND_BOUNDARY_CONTRACT.json");
        Assert.True(File.Exists(contractPath), $"Contract file not found at {contractPath}");

        using var contractDoc = JsonDocument.Parse(File.ReadAllText(contractPath));
        var example = contractDoc.RootElement
            .GetProperty("previewSupportedLocales")
            .GetProperty("queryExample");

        var exampleQuery = example.GetProperty("query").GetString()!;
        var expected = example.GetProperty("expectedResponse").GetProperty("data").GetProperty("previewSupportedLocales");

        var (client, _) = CreateLoopbackClient();
        var (response, _, doc) = await PostGraphQLAsync(client, exampleQuery);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var actual = doc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");

            Assert.Equal(
                expected.GetProperty("supportedLocales").EnumerateArray().Select(e => e.GetString()).ToArray(),
                actual.GetProperty("supportedLocales").EnumerateArray().Select(e => e.GetString()).ToArray());
            Assert.Equal(
                expected.GetProperty("defaultLocale").GetString(),
                actual.GetProperty("defaultLocale").GetString());

            var expectedOptions = expected.GetProperty("localeOptions").EnumerateArray().ToList();
            var actualOptions = actual.GetProperty("localeOptions").EnumerateArray().ToList();
            Assert.Equal(expectedOptions.Count, actualOptions.Count);
            for (var i = 0; i < expectedOptions.Count; i++)
            {
                foreach (var prop in expectedOptions[i].EnumerateObject())
                {
                    Assert.Equal(prop.Value.ToString(), actualOptions[i].GetProperty(prop.Name).ToString());
                }
            }

            var expectedCopies = expected.GetProperty("localizedBoundaryCopy").EnumerateArray().ToList();
            var actualCopies = actual.GetProperty("localizedBoundaryCopy").EnumerateArray().ToList();
            Assert.Equal(expectedCopies.Count, actualCopies.Count);
            for (var i = 0; i < expectedCopies.Count; i++)
            {
                foreach (var prop in expectedCopies[i].EnumerateObject())
                {
                    Assert.Equal(prop.Value.ValueKind, actualCopies[i].GetProperty(prop.Name).ValueKind);
                    Assert.Equal(prop.Value.ToString(), actualCopies[i].GetProperty(prop.Name).ToString());
                }
            }
        }
    }

    [Theory]
    [InlineData("en-IN", false)]
    [InlineData("hi-IN", true)]
    [InlineData("mr-IN", true)]
    public async Task PreviewSupportedLocales_ValidLocaleFilter_ReturnsSingleMatchingLocalizedCopy(
        string locale,
        bool expectDraftDisclaimer)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SupportedLocalesQuery, new { locale });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var payload = doc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");
            AssertDefaultLocaleDeclarations(payload);

            var copy = Assert.Single(payload.GetProperty("localizedBoundaryCopy").EnumerateArray());
            Assert.Equal(locale, copy.GetProperty("locale").GetString());
            Assert.False(string.IsNullOrWhiteSpace(copy.GetProperty("nonRecommendationNotice").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(copy.GetProperty("syntheticPreviewNotice").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(copy.GetProperty("localePilotScopeNotice").GetString()));
            if (expectDraftDisclaimer)
            {
                Assert.Equal(JsonValueKind.String, copy.GetProperty("draftTranslationDisclaimer").ValueKind);
                Assert.False(string.IsNullOrWhiteSpace(copy.GetProperty("draftTranslationDisclaimer").GetString()));
            }
            else
            {
                Assert.Equal(JsonValueKind.Null, copy.GetProperty("draftTranslationDisclaimer").ValueKind);
            }
        }
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("ta-IN")]
    [InlineData("de-DE")]
    [InlineData("EN-in")]
    public async Task PreviewSupportedLocales_UnknownLocale_FallsBackDeterministicallyToEnglishIndia(string unknownLocale)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SupportedLocalesQuery, new { locale = unknownLocale });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var payload = doc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");
            AssertDefaultLocaleDeclarations(payload);

            var fallbackCopy = Assert.Single(payload.GetProperty("localizedBoundaryCopy").EnumerateArray());
            Assert.Equal("en-IN", fallbackCopy.GetProperty("locale").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.NonRecommendationNotice, fallbackCopy.GetProperty("nonRecommendationNotice").GetString());
            Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.SyntheticPreviewNotice, fallbackCopy.GetProperty("syntheticPreviewNotice").GetString());
            Assert.Equal(JsonValueKind.Null, fallbackCopy.GetProperty("draftTranslationDisclaimer").ValueKind);
            Assert.Equal(PreviewLocaleBoundaryConstants.EnglishIndia.LocalePilotScopeNotice, fallbackCopy.GetProperty("localePilotScopeNotice").GetString());
        }
    }

    [Theory]
    [InlineData("", "INVALID_LOCALE")]
    [InlineData("   ", "INVALID_LOCALE")]
    [InlineData("en-IN;DROP TABLE", "MALFORMED_LOCALE")]
    [InlineData("<script>alert(1)</script>", "MALFORMED_LOCALE")]
    [InlineData("en IN", "MALFORMED_LOCALE")]
    [InlineData("en/IN", "MALFORMED_LOCALE")]
    [InlineData("en-IN-very-long-subtag-exceeding-limit", "MALFORMED_LOCALE")]
    [InlineData("hdfc", "FORBIDDEN_LOCALE_VALUE")]
    [InlineData("sbi", "FORBIDDEN_LOCALE_VALUE")]
    [InlineData("jwt_token", "FORBIDDEN_LOCALE_VALUE")]
    [InlineData("access_token", "FORBIDDEN_LOCALE_VALUE")]
    [InlineData("Bearer abc", "FORBIDDEN_LOCALE_VALUE")]
    public async Task PreviewSupportedLocales_InvalidLocaleFilter_RejectsWithStructuredValidationError(
        string invalidLocale,
        string expectedCode)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SupportedLocalesQuery, new { locale = invalidLocale });

        using (response)
        using (doc)
        {
            Assert.False(response.Headers.Contains("Set-Cookie"));
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            Assert.Equal(expectedCode, error.GetProperty("extensions").GetProperty("code").GetString());
            Assert.Equal("locale", error.GetProperty("extensions").GetProperty("field").GetString());
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
        }
    }

    [Fact]
    public async Task PreviewSupportedLocales_HttpGet_ReturnsReadOnlyLocalesWithoutSessionOrCorsHeaders()
    {
        var (client, _) = CreateLoopbackClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var query = Uri.EscapeDataString("{ previewSupportedLocales(locale: \"mr-IN\") { supportedLocales defaultLocale localizedBoundaryCopy { locale draftTranslationDisclaimer } } }");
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
        var payload = doc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");
        Assert.Equal(["en-IN", "hi-IN", "mr-IN"], payload.GetProperty("supportedLocales").EnumerateArray().Select(e => e.GetString()!).ToArray());
        Assert.Equal("en-IN", payload.GetProperty("defaultLocale").GetString());
        var copy = Assert.Single(payload.GetProperty("localizedBoundaryCopy").EnumerateArray());
        Assert.Equal("mr-IN", copy.GetProperty("locale").GetString());
        Assert.Equal(PreviewLocaleBoundaryConstants.MarathiIndia.DraftTranslationDisclaimer, copy.GetProperty("draftTranslationDisclaimer").GetString());
    }

    [Fact]
    public async Task PreviewSupportedLocales_ForgedAuthAndSessionHeaders_HaveZeroAuthOrPersistenceSideEffects()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, SupportedLocalesQuery, configureRequest: request =>
        {
            request.Headers.Add("Authorization", "Bearer forged.token.value");
            request.Headers.Add("Cookie", "session=forged-session; locale=fr-FR");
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

            var payload = doc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");
            AssertDefaultLocaleDeclarations(payload);
            Assert.Equal(3, payload.GetProperty("localizedBoundaryCopy").GetArrayLength());
        }
    }

    [Theory]
    [InlineData("mutation { previewSupportedLocales { defaultLocale } }")]
    [InlineData("mutation { setLocale(locale: \"hi-IN\") { defaultLocale } }")]
    [InlineData("subscription { previewSupportedLocales { defaultLocale } }")]
    [InlineData("{ previewSupportedLocales(userId: \"forged\") { defaultLocale } }")]
    [InlineData("{ previewSupportedLocales(persist: true) { defaultLocale } }")]
    [InlineData("{ previewSupportedLocales { accessToken jwtToken refreshToken password secretKey } }")]
    [InlineData("{ previewSupportedLocales { localeOptions { apiKey } } }")]
    [InlineData("{ previewSupportedLocales { localizedBoundaryCopy { token } } }")]
    public async Task PreviewSupportedLocales_DisallowedOperationsOrFields_RejectedWithZeroResolverInvocations(string rejectedQuery)
    {
        var service = new CountingThrowingPreviewSupportedLocalesRead();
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
    public async Task PreviewSupportedLocales_ServiceFailure_RedactsInternalExceptionDetails()
    {
        var service = new CountingThrowingPreviewSupportedLocalesRead();
        var (client, _) = CreateLoopbackClient(service, "Production");

        var (response, rawBody, doc) = await PostGraphQLAsync(client, SupportedLocalesQuery);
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
