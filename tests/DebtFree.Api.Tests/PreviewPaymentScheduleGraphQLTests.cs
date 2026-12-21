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

public class PreviewPaymentScheduleGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_PAYMENT_SCHEDULE_SENTINEL";
    private static readonly Regex PaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);

    private const string PaymentScheduleQuery = """
        query GetPreviewPaymentSchedule(
          $strategy: String
          $extraMonthlyPaymentPaise: String
          $limit: Int
          $offset: Int
          $referenceDate: String
        ) {
          previewPaymentSchedule(
            strategy: $strategy
            extraMonthlyPaymentPaise: $extraMonthlyPaymentPaise
            limit: $limit
            offset: $offset
            referenceDate: $referenceDate
          ) {
            currency
            strategy
            extraMonthlyPaymentPaise
            referenceDate
            installmentCount
            totalCount
            limit
            offset
            hasMore
            totalPrincipalPaise
            totalInterestPaise
            totalPaidPaise
            debtFreeDate
            isSynthetic
            isVerifiedSource
            isReadOnlyPreview
            provenanceStatus
            boundaryNotice
            recommendationNotice
            installments {
              installmentNumber
              dueDate
              principalPaise
              interestPaise
              totalPaise
              remainingBalancePaise
            }
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPreviewPaymentScheduleRead : IPreviewPaymentScheduleRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewPaymentScheduleResult> GetPreviewPaymentSchedule(
            string? strategy = null,
            string? extraMonthlyPaymentPaise = null,
            int? limit = null,
            int? offset = null,
            string? referenceDate = null)
        {
            Interlocked.Increment(ref _invocations);
            throw new InvalidOperationException(Sentinel);
        }
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewPaymentScheduleRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPaymentScheduleRead));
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

    private static void AssertZeroCredentialTelemetryOrBankBrandExposure(HttpResponseMessage response, string rawBody)
    {
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));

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

    private static void AssertPaiseJsonString(JsonElement element, string fieldName)
    {
        Assert.Equal(JsonValueKind.String, element.ValueKind);
        var text = element.GetString()!;
        Assert.True(PaiseRegex.IsMatch(text), $"Field '{fieldName}' must be non-negative integer paise string, got '{text}'.");
    }

    private static void AssertFullScheduleOrderingAndConservation(JsonElement schedule)
    {
        AssertPaiseJsonString(schedule.GetProperty("extraMonthlyPaymentPaise"), "extraMonthlyPaymentPaise");
        AssertPaiseJsonString(schedule.GetProperty("totalPrincipalPaise"), "totalPrincipalPaise");
        AssertPaiseJsonString(schedule.GetProperty("totalInterestPaise"), "totalInterestPaise");
        AssertPaiseJsonString(schedule.GetProperty("totalPaidPaise"), "totalPaidPaise");

        var initialPrincipal = BigInteger.Parse(PreviewPayoffStrategyConstants.InitialTotalPrincipalPaise, CultureInfo.InvariantCulture);
        var totalPrincipal = BigInteger.Parse(schedule.GetProperty("totalPrincipalPaise").GetString()!, CultureInfo.InvariantCulture);
        var totalInterest = BigInteger.Parse(schedule.GetProperty("totalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
        var totalPaid = BigInteger.Parse(schedule.GetProperty("totalPaidPaise").GetString()!, CultureInfo.InvariantCulture);

        Assert.Equal(initialPrincipal, totalPrincipal);
        Assert.Equal(totalPrincipal + totalInterest, totalPaid);

        var installments = schedule.GetProperty("installments").EnumerateArray().ToList();
        Assert.Equal(schedule.GetProperty("totalCount").GetInt32(), installments.Count);
        Assert.Equal(installments.Count, schedule.GetProperty("installmentCount").GetInt32());
        Assert.False(schedule.GetProperty("hasMore").GetBoolean());

        var prevRemaining = initialPrincipal;
        var sumPrincipal = BigInteger.Zero;
        var sumInterest = BigInteger.Zero;
        var sumTotal = BigInteger.Zero;
        DateOnly? prevDueDate = null;

        for (var i = 0; i < installments.Count; i++)
        {
            var inst = installments[i];
            var number = inst.GetProperty("installmentNumber").GetInt32();
            Assert.Equal(i + 1, number);

            var dueDateText = inst.GetProperty("dueDate").GetString()!;
            Assert.EndsWith("-05", dueDateText, StringComparison.Ordinal);
            Assert.True(DateOnly.TryParseExact(dueDateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dueDate));
            if (prevDueDate.HasValue)
            {
                Assert.True(dueDate > prevDueDate.Value, $"Installment {number} date {dueDateText} must follow {prevDueDate.Value:yyyy-MM-dd}.");
                Assert.Equal(prevDueDate.Value.AddMonths(1), dueDate);
            }
            prevDueDate = dueDate;

            var principalEl = inst.GetProperty("principalPaise");
            var interestEl = inst.GetProperty("interestPaise");
            var totalEl = inst.GetProperty("totalPaise");
            var remainingEl = inst.GetProperty("remainingBalancePaise");

            AssertPaiseJsonString(principalEl, "principalPaise");
            AssertPaiseJsonString(interestEl, "interestPaise");
            AssertPaiseJsonString(totalEl, "totalPaise");
            AssertPaiseJsonString(remainingEl, "remainingBalancePaise");

            var principal = BigInteger.Parse(principalEl.GetString()!, CultureInfo.InvariantCulture);
            var interest = BigInteger.Parse(interestEl.GetString()!, CultureInfo.InvariantCulture);
            var total = BigInteger.Parse(totalEl.GetString()!, CultureInfo.InvariantCulture);
            var remaining = BigInteger.Parse(remainingEl.GetString()!, CultureInfo.InvariantCulture);

            Assert.True(principal >= BigInteger.Zero);
            Assert.True(interest >= BigInteger.Zero);
            Assert.True(total > BigInteger.Zero);
            Assert.True(remaining >= BigInteger.Zero);
            Assert.Equal(principal + interest, total);
            Assert.Equal(prevRemaining - principal, remaining);

            prevRemaining = remaining;
            sumPrincipal += principal;
            sumInterest += interest;
            sumTotal += total;
        }

        Assert.Equal(BigInteger.Zero, prevRemaining);
        Assert.Equal(totalPrincipal, sumPrincipal);
        Assert.Equal(totalInterest, sumInterest);
        Assert.Equal(totalPaid, sumTotal);
        Assert.Equal(installments[^1].GetProperty("dueDate").GetString(), schedule.GetProperty("debtFreeDate").GetString());
    }

    [Fact]
    public async Task PreviewPaymentSchedule_DefaultArguments_ReturnsOrderedSnowballScheduleAndProvenance()
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            "{ previewPaymentSchedule { currency strategy extraMonthlyPaymentPaise referenceDate installmentCount totalCount limit offset hasMore totalPrincipalPaise totalInterestPaise totalPaidPaise debtFreeDate isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus boundaryNotice recommendationNotice installments { installmentNumber dueDate principalPaise interestPaise totalPaise remainingBalancePaise } } }");

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryOrBankBrandExposure(response, rawBody);

            var schedule = doc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal("INR", schedule.GetProperty("currency").GetString());
            Assert.Equal("snowball", schedule.GetProperty("strategy").GetString());
            Assert.Equal("0", schedule.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal("2026-11-18", schedule.GetProperty("referenceDate").GetString());
            Assert.Equal(17, schedule.GetProperty("installmentCount").GetInt32());
            Assert.Equal(17, schedule.GetProperty("totalCount").GetInt32());
            Assert.Equal(24, schedule.GetProperty("limit").GetInt32());
            Assert.Equal(0, schedule.GetProperty("offset").GetInt32());
            Assert.False(schedule.GetProperty("hasMore").GetBoolean());
            Assert.Equal("14000000", schedule.GetProperty("totalPrincipalPaise").GetString());
            Assert.Equal("2981930", schedule.GetProperty("totalInterestPaise").GetString());
            Assert.Equal("16981930", schedule.GetProperty("totalPaidPaise").GetString());
            Assert.Equal("2028-04-05", schedule.GetProperty("debtFreeDate").GetString());
            Assert.True(schedule.GetProperty("isSynthetic").GetBoolean());
            Assert.False(schedule.GetProperty("isVerifiedSource").GetBoolean());
            Assert.True(schedule.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal("synthetic_preview", schedule.GetProperty("provenanceStatus").GetString());
            Assert.Equal(PreviewPayoffStrategyConstants.BoundaryNotice, schedule.GetProperty("boundaryNotice").GetString());
            Assert.Equal(PreviewPayoffStrategyConstants.RecommendationNotice, schedule.GetProperty("recommendationNotice").GetString());

            var installments = schedule.GetProperty("installments").EnumerateArray().ToList();
            Assert.Equal(1, installments[0].GetProperty("installmentNumber").GetInt32());
            Assert.Equal("2026-12-05", installments[0].GetProperty("dueDate").GetString());
            Assert.Equal("720000", installments[0].GetProperty("principalPaise").GetString());
            Assert.Equal("280000", installments[0].GetProperty("interestPaise").GetString());
            Assert.Equal("1000000", installments[0].GetProperty("totalPaise").GetString());
            Assert.Equal("13280000", installments[0].GetProperty("remainingBalancePaise").GetString());

            Assert.Equal(2, installments[1].GetProperty("installmentNumber").GetInt32());
            Assert.Equal("2027-01-05", installments[1].GetProperty("dueDate").GetString());
            Assert.Equal("731433", installments[1].GetProperty("principalPaise").GetString());
            Assert.Equal("268567", installments[1].GetProperty("interestPaise").GetString());
            Assert.Equal("1000000", installments[1].GetProperty("totalPaise").GetString());
            Assert.Equal("12548567", installments[1].GetProperty("remainingBalancePaise").GetString());

            Assert.Equal(3, installments[2].GetProperty("installmentNumber").GetInt32());
            Assert.Equal("2027-02-05", installments[2].GetProperty("dueDate").GetString());
            Assert.Equal("743107", installments[2].GetProperty("principalPaise").GetString());
            Assert.Equal("256893", installments[2].GetProperty("interestPaise").GetString());
            Assert.Equal("1000000", installments[2].GetProperty("totalPaise").GetString());
            Assert.Equal("11805460", installments[2].GetProperty("remainingBalancePaise").GetString());

            AssertFullScheduleOrderingAndConservation(schedule);
        }
    }

    [Fact]
    public async Task PreviewPaymentSchedule_AvalancheAndExtraPayment_ConservesIntegerPaiseAndReducesInterest()
    {
        var (client, _) = CreateLoopbackClient();

        var (baselineResp, baselineBody, baselineDoc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new
            {
                strategy = "avalanche",
                extraMonthlyPaymentPaise = "0",
                limit = 120,
                offset = 0,
                referenceDate = "2026-11-18"
            });

        var (accelResp, accelBody, accelDoc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new
            {
                strategy = "avalanche",
                extraMonthlyPaymentPaise = "500000",
                limit = 120,
                offset = 0,
                referenceDate = "2026-11-18"
            });

        using (baselineResp)
        using (baselineDoc)
        using (accelResp)
        using (accelDoc)
        {
            Assert.Equal(HttpStatusCode.OK, baselineResp.StatusCode);
            Assert.Equal(HttpStatusCode.OK, accelResp.StatusCode);
            Assert.False(baselineDoc.RootElement.TryGetProperty("errors", out _));
            Assert.False(accelDoc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialTelemetryOrBankBrandExposure(baselineResp, baselineBody);
            AssertZeroCredentialTelemetryOrBankBrandExposure(accelResp, accelBody);

            var baseline = baselineDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal("avalanche", baseline.GetProperty("strategy").GetString());
            Assert.Equal(17, baseline.GetProperty("totalCount").GetInt32());
            Assert.Equal("2963693", baseline.GetProperty("totalInterestPaise").GetString());
            Assert.Equal("16963693", baseline.GetProperty("totalPaidPaise").GetString());
            Assert.Equal("2028-04-05", baseline.GetProperty("debtFreeDate").GetString());
            AssertFullScheduleOrderingAndConservation(baseline);

            var accelerated = accelDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal("avalanche", accelerated.GetProperty("strategy").GetString());
            Assert.Equal("500000", accelerated.GetProperty("extraMonthlyPaymentPaise").GetString());
            Assert.Equal(11, accelerated.GetProperty("totalCount").GetInt32());
            Assert.Equal("1439739", accelerated.GetProperty("totalInterestPaise").GetString());
            Assert.Equal("15439739", accelerated.GetProperty("totalPaidPaise").GetString());
            Assert.Equal("2027-10-05", accelerated.GetProperty("debtFreeDate").GetString());
            AssertFullScheduleOrderingAndConservation(accelerated);
        }
    }

    [Fact]
    public async Task PreviewPaymentSchedule_PaginationAndMax18DigitPaise_BehavesDeterministically()
    {
        var (client, _) = CreateLoopbackClient();

        var (pageResp, _, pageDoc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new { strategy = "snowball", extraMonthlyPaymentPaise = "0", limit = 3, offset = 0, referenceDate = "2026-11-18" });

        var (tailResp, _, tailDoc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new { strategy = "snowball", extraMonthlyPaymentPaise = "0", limit = 5, offset = 15, referenceDate = "2026-11-18" });

        var (beyondResp, _, beyondDoc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new { strategy = "snowball", extraMonthlyPaymentPaise = "0", limit = 10, offset = 50, referenceDate = "2026-11-18" });

        var (maxPaiseResp, maxPaiseBody, maxPaiseDoc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new { strategy = "avalanche", extraMonthlyPaymentPaise = "999999999999999999", limit = 24, offset = 0, referenceDate = "2026-12-20" });

        using (pageResp)
        using (pageDoc)
        using (tailResp)
        using (tailDoc)
        using (beyondResp)
        using (beyondDoc)
        using (maxPaiseResp)
        using (maxPaiseDoc)
        {
            var page = pageDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal(3, page.GetProperty("installmentCount").GetInt32());
            Assert.Equal(17, page.GetProperty("totalCount").GetInt32());
            Assert.True(page.GetProperty("hasMore").GetBoolean());

            var tail = tailDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal(2, tail.GetProperty("installmentCount").GetInt32());
            Assert.Equal(17, tail.GetProperty("totalCount").GetInt32());
            Assert.False(tail.GetProperty("hasMore").GetBoolean());
            var tailItems = tail.GetProperty("installments").EnumerateArray().ToList();
            Assert.Equal(16, tailItems[0].GetProperty("installmentNumber").GetInt32());
            Assert.Equal(17, tailItems[1].GetProperty("installmentNumber").GetInt32());
            Assert.Equal("0", tailItems[1].GetProperty("remainingBalancePaise").GetString());

            var beyond = beyondDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal(0, beyond.GetProperty("installmentCount").GetInt32());
            Assert.Empty(beyond.GetProperty("installments").EnumerateArray());
            Assert.Equal(17, beyond.GetProperty("totalCount").GetInt32());
            Assert.False(beyond.GetProperty("hasMore").GetBoolean());

            AssertZeroCredentialTelemetryOrBankBrandExposure(maxPaiseResp, maxPaiseBody);
            var maxSchedule = maxPaiseDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            Assert.Equal(1, maxSchedule.GetProperty("totalCount").GetInt32());
            Assert.Equal("2027-01-05", maxSchedule.GetProperty("debtFreeDate").GetString());
            AssertFullScheduleOrderingAndConservation(maxSchedule);
        }
    }

    [Theory]
    [InlineData("hybrid", "0", 24, 0, "2026-11-18", "INVALID_STRATEGY", "strategy")]
    [InlineData("SNOWBALL", "0", 24, 0, "2026-11-18", "INVALID_STRATEGY", "strategy")]
    [InlineData("snowball", "-100", 24, 0, "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("snowball", "10.50", 24, 0, "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("snowball", "0100", 24, 0, "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("snowball", "1000000000000000000", 24, 0, "2026-11-18", "INVALID_PAISE_AMOUNT", "extraMonthlyPaymentPaise")]
    [InlineData("snowball", "0", 24, 0, "2026-02-30", "INVALID_CALENDAR_DATE", "referenceDate")]
    [InlineData("snowball", "0", 24, 0, "2026/11/18", "INVALID_CALENDAR_DATE", "referenceDate")]
    [InlineData("snowball", "0", 0, 0, "2026-11-18", "INVALID_LIMIT", "limit")]
    [InlineData("snowball", "0", 121, 0, "2026-11-18", "INVALID_LIMIT", "limit")]
    [InlineData("snowball", "0", 24, -1, "2026-11-18", "INVALID_OFFSET", "offset")]
    [InlineData("snowball", "0", 24, 1001, "2026-11-18", "INVALID_OFFSET", "offset")]
    public async Task PreviewPaymentSchedule_InvalidInputs_ReturnsDeterministicClientSafeErrors(
        string strategy,
        string extraMonthlyPaymentPaise,
        int limit,
        int offset,
        string referenceDate,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            PaymentScheduleQuery,
            new { strategy, extraMonthlyPaymentPaise, limit, offset, referenceDate });

        using (response)
        using (doc)
        {
            AssertZeroCredentialTelemetryOrBankBrandExposure(response, rawBody);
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
    public async Task PreviewPaymentSchedule_ServiceExceptionAndGetQuery_RedactsErrorsAndServesLoopback(string? environmentName)
    {
        var throwingService = new CountingThrowingPreviewPaymentScheduleRead();
        var (throwingClient, _) = CreateLoopbackClient(throwingService, environmentName);

        var (throwResp, throwBody, throwDoc) = await PostGraphQLAsync(
            throwingClient,
            "{ previewPaymentSchedule { totalCount } }");

        using (throwResp)
        using (throwDoc)
        {
            Assert.Equal(1, throwingService.Invocations);
            Assert.DoesNotContain(Sentinel, throwBody, StringComparison.Ordinal);
            AssertZeroCredentialTelemetryOrBankBrandExposure(throwResp, throwBody);
            Assert.True(throwDoc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
        }

        var (healthyClient, _) = CreateLoopbackClient(environmentName: environmentName);
        var encodedQuery = Uri.EscapeDataString("{ previewPaymentSchedule(limit: 2, offset: 0) { currency strategy installmentCount totalCount debtFreeDate } }");
        using var getResponse = await healthyClient.GetAsync($"/graphql?query={encodedQuery}");
        var getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        AssertZeroCredentialTelemetryOrBankBrandExposure(getResponse, getBody);
        using var getDoc = JsonDocument.Parse(getBody);
        Assert.False(getDoc.RootElement.TryGetProperty("errors", out _));
        var payload = getDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
        Assert.Equal("INR", payload.GetProperty("currency").GetString());
        Assert.Equal("snowball", payload.GetProperty("strategy").GetString());
        Assert.Equal(2, payload.GetProperty("installmentCount").GetInt32());
        Assert.Equal(17, payload.GetProperty("totalCount").GetInt32());
        Assert.Equal("2028-04-05", payload.GetProperty("debtFreeDate").GetString());
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
