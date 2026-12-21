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

public class PreviewEmergencyBufferGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_EMERGENCY_BUFFER_SENTINEL";
    private static readonly Regex InputPaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);
    private static readonly Regex ComputedPaiseRegex = new("^(0|[1-9][0-9]{0,19})$", RegexOptions.Compiled);

    private const string EmergencyBufferQuery = """
        query GetPreviewEmergencyBuffer(
          $scenario: String
          $liquidReservePaise: String
          $monthlyEssentialPaise: String
          $targetMonths: Int
        ) {
          previewEmergencyBuffer(
            scenario: $scenario
            liquidReservePaise: $liquidReservePaise
            monthlyEssentialPaise: $monthlyEssentialPaise
            targetMonths: $targetMonths
          ) {
            currency
            scenario
            targetMonths
            liquidReservePaise
            monthlyEssentialPaise
            targetBufferPaise
            shortfallOrSurplusPaise
            shortfallPaise
            surplusPaise
            coverageMonthsTenths
            bufferStatus
            statusLabel
            isAvailable
            unavailableReason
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

    private sealed class CountingThrowingPreviewEmergencyBufferRead : IPreviewEmergencyBufferRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewEmergencyBufferResult> GetPreviewEmergencyBuffer(
            string? scenario = null,
            string? liquidReservePaise = null,
            string? monthlyEssentialPaise = null,
            int? targetMonths = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewEmergencyBufferRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewEmergencyBufferRead));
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

    private static void AssertPaiseJsonString(JsonElement element, string fieldName, Regex regex)
    {
        Assert.Equal(JsonValueKind.String, element.ValueKind);
        var text = element.GetString()!;
        Assert.True(regex.IsMatch(text), $"Field '{fieldName}' must be non-negative integer paise string, got '{text}'.");
    }

    private static void AssertSyntheticProvenance(JsonElement payload, string expectedProvenanceStatus, int expectedTargetMonths)
    {
        Assert.Equal("INR", payload.GetProperty("currency").GetString());
        Assert.Equal(expectedTargetMonths, payload.GetProperty("targetMonths").GetInt32());
        Assert.True(payload.GetProperty("isSynthetic").GetBoolean());
        Assert.False(payload.GetProperty("isVerifiedSource").GetBoolean());
        Assert.True(payload.GetProperty("isReadOnlyPreview").GetBoolean());
        Assert.Equal(expectedProvenanceStatus, payload.GetProperty("provenanceStatus").GetString());
        Assert.Equal(PreviewFinancialHealthConstants.BoundaryNotice, payload.GetProperty("boundaryNotice").GetString());
        Assert.Equal(PreviewFinancialHealthConstants.BufferRecommendationNotice, payload.GetProperty("recommendationNotice").GetString());
    }

    [Fact]
    public async Task PreviewEmergencyBuffer_DefaultArguments_MatchesExactShortfallContractResponse()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            """
            {
              previewEmergencyBuffer {
                currency
                scenario
                targetMonths
                liquidReservePaise
                monthlyEssentialPaise
                targetBufferPaise
                shortfallOrSurplusPaise
                shortfallPaise
                surplusPaise
                coverageMonthsTenths
                bufferStatus
                statusLabel
                isAvailable
                unavailableReason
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

            var result = doc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(result, "synthetic_preview", 3);
            Assert.Equal("sample_shortfall", result.GetProperty("scenario").GetString());
            AssertPaiseJsonString(result.GetProperty("liquidReservePaise"), "liquidReservePaise", InputPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("monthlyEssentialPaise"), "monthlyEssentialPaise", InputPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("targetBufferPaise"), "targetBufferPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("shortfallOrSurplusPaise"), "shortfallOrSurplusPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("shortfallPaise"), "shortfallPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("surplusPaise"), "surplusPaise", ComputedPaiseRegex);
            Assert.Equal("4500000", result.GetProperty("liquidReservePaise").GetString());
            Assert.Equal("3000000", result.GetProperty("monthlyEssentialPaise").GetString());
            Assert.Equal("9000000", result.GetProperty("targetBufferPaise").GetString());
            Assert.Equal("4500000", result.GetProperty("shortfallOrSurplusPaise").GetString());
            Assert.Equal("4500000", result.GetProperty("shortfallPaise").GetString());
            Assert.Equal("0", result.GetProperty("surplusPaise").GetString());
            Assert.Equal(JsonValueKind.Number, result.GetProperty("coverageMonthsTenths").ValueKind);
            Assert.Equal(15, result.GetProperty("coverageMonthsTenths").GetInt32());
            Assert.Equal("shortfall", result.GetProperty("bufferStatus").GetString());
            Assert.Equal("Shortfall below target", result.GetProperty("statusLabel").GetString());
            Assert.True(result.GetProperty("isAvailable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("unavailableReason").ValueKind);
        }
    }

    [Theory]
    [InlineData("sample_shortfall", "4500000", "3000000", "9000000", "4500000", "4500000", "0", 15, "shortfall", "Shortfall below target")]
    [InlineData("sample_on_target", "9000000", "3000000", "9000000", "0", "0", "0", 30, "on_target", "On target")]
    [InlineData("sample_surplus", "15000000", "3000000", "9000000", "6000000", "0", "6000000", 50, "surplus", "Surplus above target")]
    [InlineData("zero_reserve", "0", "3000000", "9000000", "9000000", "9000000", "0", 0, "shortfall", "Shortfall below target")]
    public async Task PreviewEmergencyBuffer_AvailableSeedScenarios_ReturnExactBufferMathAndStatuses(
        string scenario,
        string expectedReservePaise,
        string expectedEssentialsPaise,
        string expectedTargetBufferPaise,
        string expectedMagnitudePaise,
        string expectedShortfallPaise,
        string expectedSurplusPaise,
        int expectedCoverageTenths,
        string expectedStatus,
        string expectedStatusLabel)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new { scenario });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);

            var result = doc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(result, "synthetic_preview", 3);
            Assert.Equal(scenario, result.GetProperty("scenario").GetString());
            AssertPaiseJsonString(result.GetProperty("liquidReservePaise"), "liquidReservePaise", InputPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("monthlyEssentialPaise"), "monthlyEssentialPaise", InputPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("targetBufferPaise"), "targetBufferPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("shortfallOrSurplusPaise"), "shortfallOrSurplusPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("shortfallPaise"), "shortfallPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("surplusPaise"), "surplusPaise", ComputedPaiseRegex);
            Assert.Equal(expectedReservePaise, result.GetProperty("liquidReservePaise").GetString());
            Assert.Equal(expectedEssentialsPaise, result.GetProperty("monthlyEssentialPaise").GetString());
            Assert.Equal(expectedTargetBufferPaise, result.GetProperty("targetBufferPaise").GetString());
            Assert.Equal(expectedMagnitudePaise, result.GetProperty("shortfallOrSurplusPaise").GetString());
            Assert.Equal(expectedShortfallPaise, result.GetProperty("shortfallPaise").GetString());
            Assert.Equal(expectedSurplusPaise, result.GetProperty("surplusPaise").GetString());
            Assert.Equal(expectedCoverageTenths, result.GetProperty("coverageMonthsTenths").GetInt32());
            Assert.Equal(expectedStatus, result.GetProperty("bufferStatus").GetString());
            Assert.Equal(expectedStatusLabel, result.GetProperty("statusLabel").GetString());
            Assert.True(result.GetProperty("isAvailable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("unavailableReason").ValueKind);
        }
    }

    [Theory]
    [InlineData("4500000", "3000000", 1, "3000000", "1500000", "0", "1500000", 15, "surplus", "Surplus above target")]
    [InlineData("18000000", "3000000", 6, "18000000", "0", "0", "0", 60, "on_target", "On target")]
    [InlineData("9000000", "3000000", 12, "36000000", "27000000", "27000000", "0", 30, "shortfall", "Shortfall below target")]
    [InlineData("14", "100", 1, "100", "86", "86", "0", 1, "shortfall", "Shortfall below target")]
    [InlineData("15", "100", 1, "100", "85", "85", "0", 2, "shortfall", "Shortfall below target")]
    [InlineData("999999999999999999", "999999999999999999", 12, "11999999999999999988", "10999999999999999989", "10999999999999999989", "0", 10, "shortfall", "Shortfall below target")]
    [InlineData("999999999999999999", "1", 12, "12", "999999999999999987", "0", "999999999999999987", 12000, "surplus", "Surplus above target")]
    public async Task PreviewEmergencyBuffer_ConfigurableTargetMonthsHalfUpRoundingAnd18DigitPaise_ComputeExactIntegerMath(
        string liquidReservePaise,
        string monthlyEssentialPaise,
        int targetMonths,
        string expectedTargetBufferPaise,
        string expectedMagnitudePaise,
        string expectedShortfallPaise,
        string expectedSurplusPaise,
        int expectedCoverageTenths,
        string expectedStatus,
        string expectedStatusLabel)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new
            {
                scenario = "sample_shortfall",
                liquidReservePaise,
                monthlyEssentialPaise,
                targetMonths
            });

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);

            var result = doc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(result, "synthetic_preview", targetMonths);
            AssertPaiseJsonString(result.GetProperty("liquidReservePaise"), "liquidReservePaise", InputPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("monthlyEssentialPaise"), "monthlyEssentialPaise", InputPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("targetBufferPaise"), "targetBufferPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("shortfallOrSurplusPaise"), "shortfallOrSurplusPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("shortfallPaise"), "shortfallPaise", ComputedPaiseRegex);
            AssertPaiseJsonString(result.GetProperty("surplusPaise"), "surplusPaise", ComputedPaiseRegex);
            Assert.Equal(liquidReservePaise, result.GetProperty("liquidReservePaise").GetString());
            Assert.Equal(monthlyEssentialPaise, result.GetProperty("monthlyEssentialPaise").GetString());
            Assert.Equal(expectedTargetBufferPaise, result.GetProperty("targetBufferPaise").GetString());
            Assert.Equal(expectedMagnitudePaise, result.GetProperty("shortfallOrSurplusPaise").GetString());
            Assert.Equal(expectedShortfallPaise, result.GetProperty("shortfallPaise").GetString());
            Assert.Equal(expectedSurplusPaise, result.GetProperty("surplusPaise").GetString());
            Assert.Equal(expectedCoverageTenths, result.GetProperty("coverageMonthsTenths").GetInt32());
            Assert.Equal(expectedStatus, result.GetProperty("bufferStatus").GetString());
            Assert.Equal(expectedStatusLabel, result.GetProperty("statusLabel").GetString());
            Assert.True(result.GetProperty("isAvailable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("unavailableReason").ValueKind);
        }
    }

    [Fact]
    public async Task PreviewEmergencyBuffer_MissingInputsAndZeroEssentials_PreserveNullsAndUnavailableNeverCoercedToZero()
    {
        var (client, _) = CreateLoopbackClient();

        var (missingResp, missingBody, missingDoc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new { scenario = "missing_inputs", targetMonths = 6 });

        var (partialReserveResp, partialReserveBody, partialReserveDoc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new { scenario = "missing_inputs", liquidReservePaise = "0" });

        var (partialEssentialsResp, partialEssentialsBody, partialEssentialsDoc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new { scenario = "missing_inputs", monthlyEssentialPaise = "3000000" });

        var (zeroEssentialsResp, zeroEssentialsBody, zeroEssentialsDoc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new { scenario = "zero_essentials" });

        using (missingResp)
        using (missingDoc)
        using (partialReserveResp)
        using (partialReserveDoc)
        using (partialEssentialsResp)
        using (partialEssentialsDoc)
        using (zeroEssentialsResp)
        using (zeroEssentialsDoc)
        {
            Assert.Equal(HttpStatusCode.OK, missingResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, partialReserveResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, partialEssentialsResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, zeroEssentialsResp.StatusCode);
            Assert.False(missingDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(partialReserveDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(partialEssentialsDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(zeroEssentialsDoc.RootElement.TryGetProperty("errors", out _));

            AssertZeroCredentialTelemetryStorageOrBankExposure(missingResp, missingBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(partialReserveResp, partialReserveBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(partialEssentialsResp, partialEssentialsBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(zeroEssentialsResp, zeroEssentialsBody);

            var missing = missingDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(missing, "unavailable", 6);
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("liquidReservePaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("monthlyEssentialPaise").ValueKind);
            AssertUnavailableDerivedFields(missing, "missing_inputs");

            var partialReserve = partialReserveDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(partialReserve, "unavailable", 3);
            Assert.Equal("0", partialReserve.GetProperty("liquidReservePaise").GetString());
            Assert.Equal(JsonValueKind.Null, partialReserve.GetProperty("monthlyEssentialPaise").ValueKind);
            AssertUnavailableDerivedFields(partialReserve, "missing_inputs");

            var partialEssentials = partialEssentialsDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(partialEssentials, "unavailable", 3);
            Assert.Equal(JsonValueKind.Null, partialEssentials.GetProperty("liquidReservePaise").ValueKind);
            Assert.Equal("3000000", partialEssentials.GetProperty("monthlyEssentialPaise").GetString());
            AssertUnavailableDerivedFields(partialEssentials, "missing_inputs");

            var zeroEssentials = zeroEssentialsDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            AssertSyntheticProvenance(zeroEssentials, "unavailable", 3);
            Assert.Equal("4500000", zeroEssentials.GetProperty("liquidReservePaise").GetString());
            Assert.Equal("0", zeroEssentials.GetProperty("monthlyEssentialPaise").GetString());
            AssertUnavailableDerivedFields(zeroEssentials, "zero_essential_expenses");
        }
    }

    private static void AssertUnavailableDerivedFields(JsonElement payload, string expectedReason)
    {
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("targetBufferPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("shortfallOrSurplusPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("shortfallPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("surplusPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, payload.GetProperty("coverageMonthsTenths").ValueKind);
        Assert.Equal("unavailable", payload.GetProperty("bufferStatus").GetString());
        Assert.Equal("Unavailable", payload.GetProperty("statusLabel").GetString());
        Assert.False(payload.GetProperty("isAvailable").GetBoolean());
        Assert.Equal(expectedReason, payload.GetProperty("unavailableReason").GetString());
    }

    [Theory]
    [InlineData("", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("   ", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("SAMPLE_SHORTFALL", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("unknown", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("hdfc", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("sample_shortfall", "-100", null, null, "INVALID_PAISE_AMOUNT", "liquidReservePaise")]
    [InlineData("sample_shortfall", "10.50", null, null, "INVALID_PAISE_AMOUNT", "liquidReservePaise")]
    [InlineData("sample_shortfall", "0100", null, null, "INVALID_PAISE_AMOUNT", "liquidReservePaise")]
    [InlineData("sample_shortfall", "1000000000000000000", null, null, "INVALID_PAISE_AMOUNT", "liquidReservePaise")]
    [InlineData("sample_shortfall", "", null, null, "INVALID_PAISE_AMOUNT", "liquidReservePaise")]
    [InlineData("sample_shortfall", "abc", null, null, "INVALID_PAISE_AMOUNT", "liquidReservePaise")]
    [InlineData("sample_shortfall", null, "-1", null, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise")]
    [InlineData("sample_shortfall", null, "25.00", null, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise")]
    [InlineData("sample_shortfall", null, "01", null, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise")]
    [InlineData("sample_shortfall", null, "1000000000000000000", null, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise")]
    [InlineData("sample_shortfall", null, "", null, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise")]
    [InlineData("sample_shortfall", null, "password=secret", null, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise")]
    [InlineData("sample_shortfall", null, null, 0, "INVALID_TARGET_MONTHS", "targetMonths")]
    [InlineData("sample_shortfall", null, null, -1, "INVALID_TARGET_MONTHS", "targetMonths")]
    [InlineData("sample_shortfall", null, null, 13, "INVALID_TARGET_MONTHS", "targetMonths")]
    [InlineData("sample_shortfall", null, null, 100, "INVALID_TARGET_MONTHS", "targetMonths")]
    public async Task PreviewEmergencyBuffer_InvalidInputs_ReturnsDeterministicClientSafeErrors(
        string? scenario,
        string? liquidReservePaise,
        string? monthlyEssentialPaise,
        int? targetMonths,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            EmergencyBufferQuery,
            new { scenario, liquidReservePaise, monthlyEssentialPaise, targetMonths });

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
    [InlineData("{ previewEmergencyBuffer(liquidReservePaise: 4500000) { currency } }")]
    [InlineData("{ previewEmergencyBuffer(monthlyEssentialPaise: 3000000) { currency } }")]
    [InlineData("{ previewEmergencyBuffer(targetMonths: \"3\") { currency } }")]
    [InlineData("{ previewEmergencyBuffer(unknownArg: \"x\") { currency } }")]
    [InlineData("mutation { previewEmergencyBuffer { currency } }")]
    public async Task PreviewEmergencyBuffer_InvalidGraphQLSyntaxOrTypes_RejectedBySchemaValidation(string badQuery)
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
    public async Task PreviewEmergencyBuffer_ServiceExceptionAndGetQuery_RedactErrorsAndServeLoopback(string? environmentName)
    {
        var throwingService = new CountingThrowingPreviewEmergencyBufferRead();
        var (throwingClient, _) = CreateLoopbackClient(throwingService, environmentName);

        var (throwResp, throwBody, throwDoc) = await PostGraphQLAsync(
            throwingClient,
            "{ previewEmergencyBuffer { currency } }");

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
            "{ previewEmergencyBuffer(scenario: \"sample_on_target\", targetMonths: 3) { currency scenario targetMonths targetBufferPaise coverageMonthsTenths bufferStatus isAvailable provenanceStatus } }");
        using var getResponse = await healthyClient.GetAsync($"/graphql?query={encodedQuery}");
        var getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        AssertZeroCredentialTelemetryStorageOrBankExposure(getResponse, getBody);

        using var getDoc = JsonDocument.Parse(getBody);
        Assert.False(getDoc.RootElement.TryGetProperty("errors", out _));
        var buffer = getDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
        Assert.Equal("INR", buffer.GetProperty("currency").GetString());
        Assert.Equal("sample_on_target", buffer.GetProperty("scenario").GetString());
        Assert.Equal(3, buffer.GetProperty("targetMonths").GetInt32());
        Assert.Equal("9000000", buffer.GetProperty("targetBufferPaise").GetString());
        Assert.Equal(30, buffer.GetProperty("coverageMonthsTenths").GetInt32());
        Assert.Equal("on_target", buffer.GetProperty("bufferStatus").GetString());
        Assert.True(buffer.GetProperty("isAvailable").GetBoolean());
        Assert.Equal("synthetic_preview", buffer.GetProperty("provenanceStatus").GetString());
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
