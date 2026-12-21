using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Numerics;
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

public class PreviewPayoffStrategiesGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_PAYOFF_STRATEGIES_SENTINEL";
    private static readonly Regex PaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);

    private const string PayoffStrategiesQuery = """
        query GetPreviewPayoffStrategies(
          $extraMonthlyPaymentPaise: String
          $referenceDate: String
        ) {
          previewPayoffStrategies(
            extraMonthlyPaymentPaise: $extraMonthlyPaymentPaise
            referenceDate: $referenceDate
          ) {
            currency
            referenceDate
            extraMonthlyPaymentPaise
            interestDifferencePaise
            monthsDifference
            isSynthetic
            isVerifiedSource
            isReadOnlyPreview
            provenanceStatus
            boundaryNotice
            recommendationNotice
            snowball {
              strategy
              orderingRule
              payoffMonths
              totalInterestPaise
              totalPrincipalPaise
              totalPaidPaise
              debtFreeDate
            }
            avalanche {
              strategy
              orderingRule
              payoffMonths
              totalInterestPaise
              totalPrincipalPaise
              totalPaidPaise
              debtFreeDate
            }
          }
        }
        """;

    private const string InterestSavingsQuery = """
        query GetPreviewInterestSavings(
          $extraMonthlyPaymentPaise: String
          $strategy: String
          $referenceDate: String
        ) {
          previewInterestSavings(
            extraMonthlyPaymentPaise: $extraMonthlyPaymentPaise
            strategy: $strategy
            referenceDate: $referenceDate
          ) {
            currency
            strategy
            referenceDate
            extraMonthlyPaymentPaise
            baselinePayoffMonths
            baselineTotalInterestPaise
            baselineDebtFreeDate
            acceleratedPayoffMonths
            acceleratedTotalInterestPaise
            acceleratedDebtFreeDate
            totalInterestSavedPaise
            monthsSaved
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

    private sealed class CountingThrowingPreviewPayoffStrategiesRead : IPreviewPayoffStrategiesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewPayoffStrategiesResult> GetPreviewPayoffStrategies(
            string? extraMonthlyPaymentPaise = null,
            string? referenceDate = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }

        public PreviewValidationResult<PreviewInterestSavingsResult> GetPreviewInterestSavings(
            string? extraMonthlyPaymentPaise = null,
            string? strategy = null,
            string? referenceDate = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewPayoffStrategiesRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPayoffStrategiesRead));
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

    private static void AssertSyntheticProvenance(JsonElement payload)
    {
        Assert.Equal("INR", payload.GetProperty("currency").GetString());
        Assert.True(payload.GetProperty("isSynthetic").GetBoolean());
        Assert.False(payload.GetProperty("isVerifiedSource").GetBoolean());
        Assert.True(payload.GetProperty("isReadOnlyPreview").GetBoolean());
        Assert.Equal("synthetic_preview", payload.GetProperty("provenanceStatus").GetString());
        Assert.Equal(PreviewPayoffStrategyConstants.BoundaryNotice, payload.GetProperty("boundaryNotice").GetString());
        Assert.Equal(PreviewPayoffStrategyConstants.RecommendationNotice, payload.GetProperty("recommendationNotice").GetString());
    }

    private static void AssertOutcomeConservation(
        JsonElement outcome,
        string expectedStrategy,
        string expectedOrderingRule)
    {
        Assert.Equal(expectedStrategy, outcome.GetProperty("strategy").GetString());
        Assert.Equal(expectedOrderingRule, outcome.GetProperty("orderingRule").GetString());
        Assert.True(outcome.GetProperty("payoffMonths").GetInt32() > 0);

        AssertPaiseJsonString(outcome.GetProperty("totalInterestPaise"), "totalInterestPaise");
        AssertPaiseJsonString(outcome.GetProperty("totalPrincipalPaise"), "totalPrincipalPaise");
        AssertPaiseJsonString(outcome.GetProperty("totalPaidPaise"), "totalPaidPaise");

        var principal = BigInteger.Parse(outcome.GetProperty("totalPrincipalPaise").GetString()!, CultureInfo.InvariantCulture);
        var interest = BigInteger.Parse(outcome.GetProperty("totalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
        var paid = BigInteger.Parse(outcome.GetProperty("totalPaidPaise").GetString()!, CultureInfo.InvariantCulture);

        Assert.Equal(BigInteger.Parse(PreviewPayoffStrategyConstants.InitialTotalPrincipalPaise, CultureInfo.InvariantCulture), principal);
        Assert.Equal(principal + interest, paid);

        var debtFreeDate = outcome.GetProperty("debtFreeDate").GetString()!;
        Assert.EndsWith("-05", debtFreeDate, StringComparison.Ordinal);
        Assert.True(DateOnly.TryParseExact(debtFreeDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _));
    }

    [Fact]
    public async Task PreviewPayoffStrategies_DefaultArguments_ComparesSnowballAndAvalancheExactContract()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            """
            {
              previewPayoffStrategies {
                currency
                referenceDate
                extraMonthlyPaymentPaise
                interestDifferencePaise
                monthsDifference
                isSynthetic
                isVerifiedSource
                isReadOnlyPreview
                provenanceStatus
                boundaryNotice
                recommendationNotice
                snowball {
                  strategy
                  orderingRule
                  payoffMonths
                  totalInterestPaise
                  totalPrincipalPaise
                  totalPaidPaise
                  debtFreeDate
                }
                avalanche {
                  strategy
                  orderingRule
                  payoffMonths
                  totalInterestPaise
                  totalPrincipalPaise
                  totalPaidPaise
                  debtFreeDate
                }
              }
            }
            """);

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(response, rawBody);

            var result = doc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies");
            AssertSyntheticProvenance(result);
            Assert.Equal("2026-11-18", result.GetProperty("referenceDate").GetString());
            Assert.Equal("0", result.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal("18237", result.GetProperty("interestDifferencePaise").GetString());
            Assert.Equal(0, result.GetProperty("monthsDifference").GetInt32());

            var snowball = result.GetProperty("snowball");
            AssertOutcomeConservation(snowball, "snowball", "lowest_balance_first");
            Assert.Equal(17, snowball.GetProperty("payoffMonths").GetInt32());
            Assert.Equal("2981930", snowball.GetProperty("totalInterestPaise").GetString());
            Assert.Equal("14000000", snowball.GetProperty("totalPrincipalPaise").GetString());
            Assert.Equal("16981930", snowball.GetProperty("totalPaidPaise").GetString());
            Assert.Equal("2028-04-05", snowball.GetProperty("debtFreeDate").GetString());

            var avalanche = result.GetProperty("avalanche");
            AssertOutcomeConservation(avalanche, "avalanche", "highest_apr_first");
            Assert.Equal(17, avalanche.GetProperty("payoffMonths").GetInt32());
            Assert.Equal("2963693", avalanche.GetProperty("totalInterestPaise").GetString());
            Assert.Equal("14000000", avalanche.GetProperty("totalPrincipalPaise").GetString());
            Assert.Equal("16963693", avalanche.GetProperty("totalPaidPaise").GetString());
            Assert.Equal("2028-04-05", avalanche.GetProperty("debtFreeDate").GetString());
        }
    }

    [Fact]
    public async Task PreviewPayoffStrategies_ExtraPaymentAndMax18DigitPaise_ConservesDifferencesAndDates()
    {
        var (client, _) = CreateLoopbackClient();

        var (accelResp, accelBody, accelDoc) = await PostGraphQLAsync(
            client,
            PayoffStrategiesQuery,
            new { extraMonthlyPaymentPaise = "500000", referenceDate = "2026-12-20" });

        var (maxResp, maxBody, maxDoc) = await PostGraphQLAsync(
            client,
            PayoffStrategiesQuery,
            new { extraMonthlyPaymentPaise = PreviewContractConstants.MaxValuePaise, referenceDate = "2100-12-15" });

        using (accelResp)
        using (accelDoc)
        using (maxResp)
        using (maxDoc)
        {
            Assert.Equal(HttpStatusCode.OK, accelResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, maxResp.StatusCode);
            Assert.False(accelDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(maxDoc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(accelResp, accelBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(maxResp, maxBody);

            var accel = accelDoc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies");
            AssertSyntheticProvenance(accel);
            Assert.Equal("500000", accel.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal("2026-12-20", accel.GetProperty("referenceDate").GetString());

            var snowball = accel.GetProperty("snowball");
            var avalanche = accel.GetProperty("avalanche");
            AssertOutcomeConservation(snowball, "snowball", "lowest_balance_first");
            AssertOutcomeConservation(avalanche, "avalanche", "highest_apr_first");

            var snowballInterest = BigInteger.Parse(snowball.GetProperty("totalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
            var avalancheInterest = BigInteger.Parse(avalanche.GetProperty("totalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
            Assert.True(avalancheInterest <= snowballInterest);
            Assert.Equal(
                BigInteger.Abs(snowballInterest - avalancheInterest).ToString(CultureInfo.InvariantCulture),
                accel.GetProperty("interestDifferencePaise").GetString());
            Assert.Equal(
                Math.Abs(snowball.GetProperty("payoffMonths").GetInt32() - avalanche.GetProperty("payoffMonths").GetInt32()),
                accel.GetProperty("monthsDifference").GetInt32());

            var max = maxDoc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies");
            AssertSyntheticProvenance(max);
            Assert.Equal(PreviewContractConstants.MaxValuePaise, max.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal("0", max.GetProperty("interestDifferencePaise").GetString());
            Assert.Equal(0, max.GetProperty("monthsDifference").GetInt32());
            Assert.Equal(1, max.GetProperty("snowball").GetProperty("payoffMonths").GetInt32());
            Assert.Equal("2101-01-05", max.GetProperty("snowball").GetProperty("debtFreeDate").GetString());
            Assert.Equal(1, max.GetProperty("avalanche").GetProperty("payoffMonths").GetInt32());
            Assert.Equal("2101-01-05", max.GetProperty("avalanche").GetProperty("debtFreeDate").GetString());
        }
    }

    [Fact]
    public async Task PreviewInterestSavings_DefaultZeroExtraAndAcceleratedStrategies_MatchStrategiesComparison()
    {
        var (client, _) = CreateLoopbackClient();

        var (zeroResp, zeroBody, zeroDoc) = await PostGraphQLAsync(
            client,
            "{ previewInterestSavings { currency strategy referenceDate extraMonthlyPaymentPaise baselinePayoffMonths baselineTotalInterestPaise baselineDebtFreeDate acceleratedPayoffMonths acceleratedTotalInterestPaise acceleratedDebtFreeDate totalInterestSavedPaise monthsSaved isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus boundaryNotice recommendationNotice } }");

        var (avalancheResp, avalancheBody, avalancheDoc) = await PostGraphQLAsync(
            client,
            InterestSavingsQuery,
            new
            {
                extraMonthlyPaymentPaise = "500000",
                strategy = "avalanche",
                referenceDate = "2026-11-18"
            });

        var (snowballResp, snowballBody, snowballDoc) = await PostGraphQLAsync(
            client,
            InterestSavingsQuery,
            new
            {
                extraMonthlyPaymentPaise = "500000",
                strategy = "snowball",
                referenceDate = "2026-11-18"
            });

        var (accelStrategiesResp, _, accelStrategiesDoc) = await PostGraphQLAsync(
            client,
            PayoffStrategiesQuery,
            new
            {
                extraMonthlyPaymentPaise = "500000",
                referenceDate = "2026-11-18"
            });

        using (zeroResp)
        using (zeroDoc)
        using (avalancheResp)
        using (avalancheDoc)
        using (snowballResp)
        using (snowballDoc)
        using (accelStrategiesResp)
        using (accelStrategiesDoc)
        {
            Assert.Equal(HttpStatusCode.OK, zeroResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, avalancheResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, snowballResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, accelStrategiesResp.StatusCode);
            Assert.False(zeroDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(avalancheDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(snowballDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(accelStrategiesDoc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryStorageOrBankExposure(zeroResp, zeroBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(avalancheResp, avalancheBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(snowballResp, snowballBody);

            var zero = zeroDoc.RootElement.GetProperty("data").GetProperty("previewInterestSavings");
            AssertSyntheticProvenance(zero);
            Assert.Equal("avalanche", zero.GetProperty("strategy").GetString());
            Assert.Equal("2026-11-18", zero.GetProperty("referenceDate").GetString());
            Assert.Equal("0", zero.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal(17, zero.GetProperty("baselinePayoffMonths").GetInt32());
            Assert.Equal("2963693", zero.GetProperty("baselineTotalInterestPaise").GetString());
            Assert.Equal("2028-04-05", zero.GetProperty("baselineDebtFreeDate").GetString());
            Assert.Equal(17, zero.GetProperty("acceleratedPayoffMonths").GetInt32());
            Assert.Equal("2963693", zero.GetProperty("acceleratedTotalInterestPaise").GetString());
            Assert.Equal("2028-04-05", zero.GetProperty("acceleratedDebtFreeDate").GetString());
            Assert.Equal("0", zero.GetProperty("totalInterestSavedPaise").GetString());
            Assert.Equal(0, zero.GetProperty("monthsSaved").GetInt32());

            var avalanche = avalancheDoc.RootElement.GetProperty("data").GetProperty("previewInterestSavings");
            AssertSyntheticProvenance(avalanche);
            Assert.Equal("avalanche", avalanche.GetProperty("strategy").GetString());
            Assert.Equal("500000", avalanche.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal(17, avalanche.GetProperty("baselinePayoffMonths").GetInt32());
            Assert.Equal("2963693", avalanche.GetProperty("baselineTotalInterestPaise").GetString());
            Assert.Equal("2028-04-05", avalanche.GetProperty("baselineDebtFreeDate").GetString());
            Assert.Equal(11, avalanche.GetProperty("acceleratedPayoffMonths").GetInt32());
            Assert.Equal("1439739", avalanche.GetProperty("acceleratedTotalInterestPaise").GetString());
            Assert.Equal("2027-10-05", avalanche.GetProperty("acceleratedDebtFreeDate").GetString());
            Assert.Equal("1523954", avalanche.GetProperty("totalInterestSavedPaise").GetString());
            Assert.Equal(6, avalanche.GetProperty("monthsSaved").GetInt32());

            var snowball = snowballDoc.RootElement.GetProperty("data").GetProperty("previewInterestSavings");
            var accelSnowball = accelStrategiesDoc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies").GetProperty("snowball");
            AssertSyntheticProvenance(snowball);
            Assert.Equal("snowball", snowball.GetProperty("strategy").GetString());
            Assert.Equal(17, snowball.GetProperty("baselinePayoffMonths").GetInt32());
            Assert.Equal("2981930", snowball.GetProperty("baselineTotalInterestPaise").GetString());
            Assert.Equal("2028-04-05", snowball.GetProperty("baselineDebtFreeDate").GetString());
            Assert.Equal(accelSnowball.GetProperty("payoffMonths").GetInt32(), snowball.GetProperty("acceleratedPayoffMonths").GetInt32());
            Assert.Equal(accelSnowball.GetProperty("totalInterestPaise").GetString(), snowball.GetProperty("acceleratedTotalInterestPaise").GetString());
            Assert.Equal(accelSnowball.GetProperty("debtFreeDate").GetString(), snowball.GetProperty("acceleratedDebtFreeDate").GetString());

            var baselineInt = BigInteger.Parse(snowball.GetProperty("baselineTotalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
            var accelInt = BigInteger.Parse(snowball.GetProperty("acceleratedTotalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
            Assert.True(accelInt < baselineInt);
            Assert.Equal(
                (baselineInt - accelInt).ToString(CultureInfo.InvariantCulture),
                snowball.GetProperty("totalInterestSavedPaise").GetString());
            Assert.Equal(
                snowball.GetProperty("baselinePayoffMonths").GetInt32() - snowball.GetProperty("acceleratedPayoffMonths").GetInt32(),
                snowball.GetProperty("monthsSaved").GetInt32());
        }
    }

    [Theory]
    [InlineData("-100", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("10.50", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("0100", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("1000000000000000000", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("0", "2026-02-30", "INVALID_CALENDAR_DATE", "referenceDate")]
    [InlineData("0", "2026/11/18", "INVALID_CALENDAR_DATE", "referenceDate")]
    public async Task PreviewPayoffStrategies_InvalidInputs_ReturnsDeterministicClientSafeErrors(
        string extraMonthlyPaymentPaise,
        string referenceDate,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            PayoffStrategiesQuery,
            new { extraMonthlyPaymentPaise, referenceDate });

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
    [InlineData("-100", "avalanche", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("10.50", "avalanche", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("0100", "avalanche", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("1000000000000000000", "avalanche", "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("0", "hybrid", "2026-11-18", "INVALID_STRATEGY", "strategy")]
    [InlineData("0", "AVALANCHE", "2026-11-18", "INVALID_STRATEGY", "strategy")]
    [InlineData("0", "", "2026-11-18", "INVALID_STRATEGY", "strategy")]
    [InlineData("0", "avalanche", "2026-02-30", "INVALID_CALENDAR_DATE", "referenceDate")]
    [InlineData("0", "avalanche", "2026/11/18", "INVALID_CALENDAR_DATE", "referenceDate")]
    public async Task PreviewInterestSavings_InvalidInputs_ReturnsDeterministicClientSafeErrors(
        string extraMonthlyPaymentPaise,
        string strategy,
        string referenceDate,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            InterestSavingsQuery,
            new { extraMonthlyPaymentPaise, strategy, referenceDate });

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
    [InlineData(null)]
    [InlineData("Production")]
    public async Task PreviewPayoffStrategiesAndSavings_ServiceExceptionAndGetQueries_RedactErrorsAndServeLoopback(string? environmentName)
    {
        var throwingService = new CountingThrowingPreviewPayoffStrategiesRead();
        var (throwingClient, _) = CreateLoopbackClient(throwingService, environmentName);

        var (stratThrowResp, stratThrowBody, stratThrowDoc) = await PostGraphQLAsync(
            throwingClient,
            "{ previewPayoffStrategies { currency } }");
        var (savThrowResp, savThrowBody, savThrowDoc) = await PostGraphQLAsync(
            throwingClient,
            "{ previewInterestSavings { currency } }");

        using (stratThrowResp)
        using (stratThrowDoc)
        using (savThrowResp)
        using (savThrowDoc)
        {
            Assert.Equal(2, throwingService.Invocations);
            Assert.DoesNotContain(Sentinel, stratThrowBody, StringComparison.Ordinal);
            Assert.DoesNotContain(Sentinel, savThrowBody, StringComparison.Ordinal);
            AssertZeroCredentialTelemetryStorageOrBankExposure(stratThrowResp, stratThrowBody);
            AssertZeroCredentialTelemetryStorageOrBankExposure(savThrowResp, savThrowBody);
            Assert.True(stratThrowDoc.RootElement.TryGetProperty("errors", out var stratErrors));
            Assert.NotEmpty(stratErrors.EnumerateArray());
            Assert.True(savThrowDoc.RootElement.TryGetProperty("errors", out var savErrors));
            Assert.NotEmpty(savErrors.EnumerateArray());
        }

        var (healthyClient, _) = CreateLoopbackClient(environmentName: environmentName);
        var encodedQuery = Uri.EscapeDataString(
            "{ previewPayoffStrategies { currency interestDifferencePaise } previewInterestSavings(extraMonthlyPaymentPaise: \"500000\") { strategy totalInterestSavedPaise monthsSaved } }");
        using var getResponse = await healthyClient.GetAsync($"/graphql?query={encodedQuery}");
        var getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        AssertZeroCredentialTelemetryStorageOrBankExposure(getResponse, getBody);

        using var getDoc = JsonDocument.Parse(getBody);
        Assert.False(getDoc.RootElement.TryGetProperty("errors", out _));
        var data = getDoc.RootElement.GetProperty("data");
        Assert.Equal("INR", data.GetProperty("previewPayoffStrategies").GetProperty("currency").GetString());
        Assert.Equal("18237", data.GetProperty("previewPayoffStrategies").GetProperty("interestDifferencePaise").GetString());
        Assert.Equal("avalanche", data.GetProperty("previewInterestSavings").GetProperty("strategy").GetString());
        Assert.Equal("1523954", data.GetProperty("previewInterestSavings").GetProperty("totalInterestSavedPaise").GetString());
        Assert.Equal(6, data.GetProperty("previewInterestSavings").GetProperty("monthsSaved").GetInt32());
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
