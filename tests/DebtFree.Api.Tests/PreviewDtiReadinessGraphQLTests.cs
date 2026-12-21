namespace DebtFree.Api.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewDtiReadinessGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_DTI_READINESS_SENTINEL";
    private static readonly Regex PaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);

    private const string DtiReadinessQuery = """
        query GetPreviewDtiReadiness(
          $scenario: String
          $monthlyIncomePaise: String
          $monthlyObligationsPaise: String
        ) {
          previewDtiReadiness(
            scenario: $scenario
            monthlyIncomePaise: $monthlyIncomePaise
            monthlyObligationsPaise: $monthlyObligationsPaise
          ) {
            currency
            scenario
            monthlyIncomePaise
            monthlyObligationsPaise
            dtiBasisPoints
            band
            bandLabel
            isAvailable
            unavailableReason
            healthyThresholdBps
            moderateUpperThresholdBps
            isSynthetic
            isVerifiedSource
            isReadOnlyPreview
            provenanceStatus
            boundaryNotice
            recommendationNotice
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPreviewDtiReadinessRead : IPreviewDtiReadinessRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewDtiReadinessResult> GetPreviewDtiReadiness(
            string? scenario = null,
            string? monthlyIncomePaise = null,
            string? monthlyObligationsPaise = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewDtiReadinessRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewDtiReadinessRead));
                        if (descriptor is not null) services.Remove(descriptor);
                        services.AddSingleton(overrideService);
                    });
                }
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
        var address = new Uri(Assert.Single(addresses));
        Assert.Equal("http", address.Scheme);
        Assert.Equal("127.0.0.1", address.Host);
        Assert.True(address.Port > 0);
        return (client, address);
    }

    private static async Task<(HttpResponseMessage Response, string RawBody, JsonDocument Document)> PostGraphQLAsync(
        HttpClient client,
        string query,
        object? variables = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        object payload = variables is null ? new { query } : new { query, variables };
        var response = await client.PostAsJsonAsync("/graphql", payload, cts.Token);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token);
        Assert.True((int)response.StatusCode < 500, $"Unexpected 5xx status {(int)response.StatusCode}: {rawBody}");
        Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Sentinel, rawBody, StringComparison.Ordinal);
        return (response, rawBody, JsonDocument.Parse(rawBody));
    }

    private static void AssertZeroCredentialTelemetryStorageOrBankExposure(HttpResponseMessage response, string rawBody)
    {
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));

        foreach (var token in PreviewContractConstants.ForbiddenCredentialTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        string[] extraTokens =
        [
            "refresh_token",
            "id_token",
            "client_secret",
            "Bearer ",
            "telemetryEnabled",
            "analyticsId",
            "localStorage",
            "sessionStorage",
            "sqlite",
            "database"
        ];
        foreach (var token in extraTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var brand in PreviewContractConstants.ForbiddenBankBrands)
        {
            Assert.DoesNotContain(brand, rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static void AssertPaiseJsonString(JsonElement element, string fieldName)
    {
        Assert.Equal(JsonValueKind.String, element.ValueKind);
        var text = element.GetString()!;
        Assert.True(PaiseRegex.IsMatch(text), $"Field '{fieldName}' must be non-negative integer paise string, got '{text}'.");
    }

    private static void AssertSyntheticProvenance(JsonElement payload, string expectedProvenanceStatus)
    {
        Assert.Equal("INR", payload.GetProperty("currency").GetString());
        Assert.Equal(3600, payload.GetProperty("healthyThresholdBps").GetInt32());
        Assert.Equal(4300, payload.GetProperty("moderateUpperThresholdBps").GetInt32());
        Assert.True(payload.GetProperty("isSynthetic").GetBoolean());
        Assert.False(payload.GetProperty("isVerifiedSource").GetBoolean());
        Assert.True(payload.GetProperty("isReadOnlyPreview").GetBoolean());
        Assert.Equal(expectedProvenanceStatus, payload.GetProperty("provenanceStatus").GetString());
        Assert.Equal(PreviewFinancialHealthConstants.BoundaryNotice, payload.GetProperty("boundaryNotice").GetString());
        Assert.Equal(PreviewFinancialHealthConstants.DtiRecommendationNotice, payload.GetProperty("recommendationNotice").GetString());
    }

    [Fact]
    public async Task PreviewDtiReadiness_DefaultArguments_MatchesExactModerateContractResponse()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            """
            {
              previewDtiReadiness {
                currency
                scenario
                monthlyIncomePaise
                monthlyObligationsPaise
                dtiBasisPoints
                band
                bandLabel
                isAvailable
                unavailableReason
                healthyThresholdBps
                moderateUpperThresholdBps
                isSynthetic
                isVerifiedSource
                isReadOnlyPreview
                provenanceStatus
                boundaryNotice
                recommendationNotice
              }
            }
            """);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);

            var result = doc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(result, "synthetic_preview");
            Assert.Equal("sample_moderate", result.GetProperty("scenario").GetString());
            AssertPaiseJsonString(result.GetProperty("monthlyIncomePaise"), "monthlyIncomePaise");
            AssertPaiseJsonString(result.GetProperty("monthlyObligationsPaise"), "monthlyObligationsPaise");
            Assert.Equal("10000000", result.GetProperty("monthlyIncomePaise").GetString());
            Assert.Equal("4000000", result.GetProperty("monthlyObligationsPaise").GetString());
            Assert.Equal(JsonValueKind.Number, result.GetProperty("dtiBasisPoints").ValueKind);
            Assert.Equal(4000, result.GetProperty("dtiBasisPoints").GetInt32());
            Assert.Equal("moderate", result.GetProperty("band").GetString());
            Assert.Equal("Moderate (36.00% - 43.00%)", result.GetProperty("bandLabel").GetString());
            Assert.True(result.GetProperty("isAvailable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("unavailableReason").ValueKind);
        }
    }

    [Theory]
    [InlineData("sample_healthy", "10000000", "2500000", 2500, "healthy", "Healthy (< 36.00%)")]
    [InlineData("sample_moderate", "10000000", "4000000", 4000, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("sample_strained", "10000000", "5200000", 5200, "strained", "Strained (> 43.00%)")]
    [InlineData("zero_obligations", "10000000", "0", 0, "healthy", "Healthy (< 36.00%)")]
    public async Task PreviewDtiReadiness_AvailableSeedScenarios_ReturnExactBasisPointsAndBands(
        string scenario,
        string expectedIncomePaise,
        string expectedObligationsPaise,
        int expectedBps,
        string expectedBand,
        string expectedBandLabel)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new { scenario });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);

            var result = doc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(result, "synthetic_preview");
            Assert.Equal(scenario, result.GetProperty("scenario").GetString());
            AssertPaiseJsonString(result.GetProperty("monthlyIncomePaise"), "monthlyIncomePaise");
            AssertPaiseJsonString(result.GetProperty("monthlyObligationsPaise"), "monthlyObligationsPaise");
            Assert.Equal(expectedIncomePaise, result.GetProperty("monthlyIncomePaise").GetString());
            Assert.Equal(expectedObligationsPaise, result.GetProperty("monthlyObligationsPaise").GetString());
            Assert.Equal(expectedBps, result.GetProperty("dtiBasisPoints").GetInt32());
            Assert.Equal(expectedBand, result.GetProperty("band").GetString());
            Assert.Equal(expectedBandLabel, result.GetProperty("bandLabel").GetString());
            Assert.True(result.GetProperty("isAvailable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("unavailableReason").ValueKind);
        }
    }

    [Theory]
    [InlineData("10000000", "3599000", 3599, "healthy", "Healthy (< 36.00%)")]
    [InlineData("10000000", "3600000", 3600, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("10000000", "4300000", 4300, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("10000000", "4301000", 4301, "strained", "Strained (> 43.00%)")]
    [InlineData("100000", "35994", 3599, "healthy", "Healthy (< 36.00%)")]
    [InlineData("100000", "35995", 3600, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("100000", "43005", 4301, "strained", "Strained (> 43.00%)")]
    [InlineData("999999999999999999", "359999999999999999", 3600, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("1", "999999999999999999", 1_000_000, "strained", "Strained (> 43.00%)")]
    public async Task PreviewDtiReadiness_BandTransitionsHalfUpRoundingAnd18DigitPaise_ComputeExactIntegerMath(
        string monthlyIncomePaise,
        string monthlyObligationsPaise,
        int expectedBps,
        string expectedBand,
        string expectedBandLabel)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new
            {
                scenario = "sample_moderate",
                monthlyIncomePaise,
                monthlyObligationsPaise
            });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);

            var result = doc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(result, "synthetic_preview");
            AssertPaiseJsonString(result.GetProperty("monthlyIncomePaise"), "monthlyIncomePaise");
            AssertPaiseJsonString(result.GetProperty("monthlyObligationsPaise"), "monthlyObligationsPaise");
            Assert.Equal(monthlyIncomePaise, result.GetProperty("monthlyIncomePaise").GetString());
            Assert.Equal(monthlyObligationsPaise, result.GetProperty("monthlyObligationsPaise").GetString());
            Assert.Equal(expectedBps, result.GetProperty("dtiBasisPoints").GetInt32());
            Assert.Equal(expectedBand, result.GetProperty("band").GetString());
            Assert.Equal(expectedBandLabel, result.GetProperty("bandLabel").GetString());
            Assert.True(result.GetProperty("isAvailable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("unavailableReason").ValueKind);
        }
    }

    [Fact]
    public async Task PreviewDtiReadiness_MissingInputsAndZeroIncome_PreserveNullsAndUnavailableNeverCoercedToZero()
    {
        var (client, _) = CreateLoopbackClient();

        var (missingResp, missingBody, missingDoc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new { scenario = "missing_inputs" });

        var (partialIncomeResp, partialIncomeBody, partialIncomeDoc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new { scenario = "missing_inputs", monthlyIncomePaise = "5000000" });

        var (partialObligationsResp, partialObligationsBody, partialObligationsDoc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new { scenario = "missing_inputs", monthlyObligationsPaise = "0" });

        var (zeroIncomeResp, zeroIncomeBody, zeroIncomeDoc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new { scenario = "zero_income" });

        using (missingResp)
        using (missingDoc)
        using (partialIncomeResp)
        using (partialIncomeDoc)
        using (partialObligationsResp)
        using (partialObligationsDoc)
        using (zeroIncomeResp)
        using (zeroIncomeDoc)
        {
            Assert.Equal(HttpStatusCode.OK, missingResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, partialIncomeResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, partialObligationsResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, zeroIncomeResp.StatusCode);
            Assert.False(missingDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(partialIncomeDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(partialObligationsDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(zeroIncomeDoc.RootElement.TryGetProperty("errors", out _));

            AssertZeroCredentialTelemetryStorageOrBankExposure(missingResp, missingBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(partialIncomeResp, partialIncomeBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(partialObligationsResp, partialObligationsBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(zeroIncomeResp, zeroIncomeBody);

            var missing = missingDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(missing, "unavailable");
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("monthlyIncomePaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("monthlyObligationsPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("dtiBasisPoints").ValueKind);
            Assert.Equal("unavailable", missing.GetProperty("band").GetString());
            Assert.Equal("Unavailable", missing.GetProperty("bandLabel").GetString());
            Assert.False(missing.GetProperty("isAvailable").GetBoolean());
            Assert.Equal("missing_inputs", missing.GetProperty("unavailableReason").GetString());

            var partialIncome = partialIncomeDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(partialIncome, "unavailable");
            Assert.Equal("5000000", partialIncome.GetProperty("monthlyIncomePaise").GetString());
            Assert.Equal(JsonValueKind.Null, partialIncome.GetProperty("monthlyObligationsPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, partialIncome.GetProperty("dtiBasisPoints").ValueKind);
            Assert.Equal("unavailable", partialIncome.GetProperty("band").GetString());
            Assert.False(partialIncome.GetProperty("isAvailable").GetBoolean());
            Assert.Equal("missing_inputs", partialIncome.GetProperty("unavailableReason").GetString());

            var partialObligations = partialObligationsDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(partialObligations, "unavailable");
            Assert.Equal(JsonValueKind.Null, partialObligations.GetProperty("monthlyIncomePaise").ValueKind);
            Assert.Equal("0", partialObligations.GetProperty("monthlyObligationsPaise").GetString());
            Assert.Equal(JsonValueKind.Null, partialObligations.GetProperty("dtiBasisPoints").ValueKind);
            Assert.Equal("unavailable", partialObligations.GetProperty("band").GetString());
            Assert.False(partialObligations.GetProperty("isAvailable").GetBoolean());
            Assert.Equal("missing_inputs", partialObligations.GetProperty("unavailableReason").GetString());

            var zeroIncome = zeroIncomeDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            AssertSyntheticProvenance(zeroIncome, "unavailable");
            Assert.Equal("0", zeroIncome.GetProperty("monthlyIncomePaise").GetString());
            Assert.Equal("2500000", zeroIncome.GetProperty("monthlyObligationsPaise").GetString());
            Assert.Equal(JsonValueKind.Null, zeroIncome.GetProperty("dtiBasisPoints").ValueKind);
            Assert.Equal("unavailable", zeroIncome.GetProperty("band").GetString());
            Assert.Equal("Unavailable", zeroIncome.GetProperty("bandLabel").GetString());
            Assert.False(zeroIncome.GetProperty("isAvailable").GetBoolean());
            Assert.Equal("zero_income", zeroIncome.GetProperty("unavailableReason").GetString());
        }
    }

    [Theory]
    [InlineData("", null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("   ", null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("SAMPLE_MODERATE", null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("unknown", null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("hdfc", null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("sample_moderate", "-100", null, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise")]
    [InlineData("sample_moderate", "10.50", null, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise")]
    [InlineData("sample_moderate", "0100", null, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise")]
    [InlineData("sample_moderate", "1000000000000000000", null, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise")]
    [InlineData("sample_moderate", "", null, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise")]
    [InlineData("sample_moderate", "abc", null, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise")]
    [InlineData("sample_moderate", null, "-1", "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise")]
    [InlineData("sample_moderate", null, "25.00", "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise")]
    [InlineData("sample_moderate", null, "01", "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise")]
    [InlineData("sample_moderate", null, "1000000000000000000", "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise")]
    [InlineData("sample_moderate", null, "", "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise")]
    [InlineData("sample_moderate", null, "password=secret", "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise")]
    public async Task PreviewDtiReadiness_InvalidInputs_ReturnsDeterministicClientSafeErrors(
        string? scenario,
        string? monthlyIncomePaise,
        string? monthlyObligationsPaise,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            DtiReadinessQuery,
            new { scenario, monthlyIncomePaise, monthlyObligationsPaise });

        using (response)
        using (doc)
        {
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            var extensions = error.GetProperty("extensions");
            Assert.Equal(expectedCode, extensions.GetProperty("code").GetString());
            Assert.Equal(expectedField, extensions.GetProperty("field").GetString());
            var message = error.GetProperty("message").GetString()!;
            Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(message));
        }
    }

    [Theory]
    [InlineData("{ previewDtiReadiness(monthlyIncomePaise: 10000000) { currency } }")]
    [InlineData("{ previewDtiReadiness(monthlyObligationsPaise: 4000000) { currency } }")]
    [InlineData("{ previewDtiReadiness(unknownArg: \"x\") { currency } }")]
    [InlineData("mutation { previewDtiReadiness { currency } }")]
    public async Task PreviewDtiReadiness_InvalidGraphQLSyntaxOrTypes_RejectedBySchemaValidation(string badQuery)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(client, badQuery);

        using (response)
        using (doc)
        {
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Production")]
    public async Task PreviewDtiReadiness_ServiceExceptionAndGetQuery_RedactErrorsAndServeLoopback(string? environmentName)
    {
        var throwingService = new CountingThrowingPreviewDtiReadinessRead();
        var (throwingClient, _) = CreateLoopbackClient(throwingService, environmentName);

        var (throwResp, throwBody, throwDoc) = await PostGraphQLAsync(
            throwingClient,
            "{ previewDtiReadiness { currency } }");

        using (throwResp)
        using (throwDoc)
        {
            Assert.Equal(1, throwingService.Invocations);
            Assert.DoesNotContain(Sentinel, throwBody, StringComparison.Ordinal);
            AssertZeroCredentialTelemetryStorageOrBankExposure(throwResp, throwBody);
            Assert.True(throwDoc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
        }

        var (healthyClient, _) = CreateLoopbackClient(environmentName: environmentName);
        var encodedQuery = Uri.EscapeDataString(
            "{ previewDtiReadiness(scenario: \"sample_healthy\") { currency scenario dtiBasisPoints band isAvailable provenanceStatus } }");
        using var getResponse = await healthyClient.GetAsync($"/graphql?query={encodedQuery}");
        var getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        AssertZeroCredentialTelemetryStorageOrBankExposure(getResponse, getBody);

        using var getDoc = JsonDocument.Parse(getBody);
        Assert.False(getDoc.RootElement.TryGetProperty("errors", out _));
        var dti = getDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
        Assert.Equal("INR", dti.GetProperty("currency").GetString());
        Assert.Equal("sample_healthy", dti.GetProperty("scenario").GetString());
        Assert.Equal(2500, dti.GetProperty("dtiBasisPoints").GetInt32());
        Assert.Equal("healthy", dti.GetProperty("band").GetString());
        Assert.True(dti.GetProperty("isAvailable").GetBoolean());
        Assert.Equal("synthetic_preview", dti.GetProperty("provenanceStatus").GetString());
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
