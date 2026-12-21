using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using DebtFree.Api;
using DebtFree.Application;
using DebtFree.Domain;
using HotChocolate.Execution;
using HotChocolate.Types;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>
/// Loopback HTTP GraphQL contract parity against DF-BE-037 (PREVIEW_PAYOFF_STRATEGIES_CONTRACT.json),
/// mathematical conservation invariant integrity, schema/security boundaries, synthetic provenance,
/// G0-G5 delivery gate preservation, and full 14-endpoint regression tests (DF-BE-001..040) for DF-BE-041.
/// </summary>
public class PreviewPayoffStrategyParityTests : IClassFixture<PreviewPayoffStrategyParityTests.LoopbackServerFixture>, IDisposable
{
    public sealed class LoopbackServerFixture : IDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public HttpClient Client { get; }
        public Uri BaseAddress { get; }

        public LoopbackServerFixture()
        {
            Factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseSetting("urls", "http://127.0.0.1:0"));
            Factory.UseKestrel();
            Client = Factory.CreateClient();
            var address = Assert.Single(
                Factory.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses);
            BaseAddress = new Uri(address);
        }

        public void Dispose()
        {
            Client.Dispose();
            Factory.Dispose();
        }
    }

    private readonly LoopbackServerFixture _fixture;

    public PreviewPayoffStrategyParityTests(LoopbackServerFixture fixture)
    {
        _fixture = fixture;
    }

    private const string Sentinel = "PRIVATE_PAYOFF_PARITY_SENTINEL";
    private static readonly Regex PaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);

    private const string PaymentScheduleQuery = """
        query ParityPaymentSchedule(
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

    private const string PayoffStrategiesQuery = """
        query ParityPayoffStrategies(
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
        query ParityInterestSavings(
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

    private const string AllFourteenEndpointsCompoundQuery = """
        query AllFourteenEndpointsRegression(
          $knownSourceId: String!,
          $draftLabel: String,
          $draftPaise: String,
          $draftDate: String,
          $consentCategory: String,
          $locale: String,
          $strategy: String,
          $extraMonthlyPaymentPaise: String,
          $referenceDate: String
        ) {
          overview {
            currency
            totalOutstandingPaise
            asOf
            source
          }
          previewSources(limit: 10, offset: 0) {
            totalCount
            limit
            offset
            isSynthetic
            isReadOnlyPreview
            items {
              id
              name
              currency
              outstandingPaise
              isVerifiedSource
              isSynthetic
            }
          }
          knownSource: previewSourceById(id: $knownSourceId) {
            isSynthetic
            isReadOnlyPreview
            item {
              id
              name
              currency
              outstandingPaise
            }
            provenance {
              fixtureId
              isVerifiedSource
              provenanceStatus
            }
          }
          previewUpcomingDue(limit: 10, referenceDate: $referenceDate, scenario: "sample_list") {
            isPreviewMode
            scenario
            totalCount
            isSynthetic
            isReadOnlyPreview
            items {
              id
              label
              currency
              amountPaise
              isSynthetic
            }
          }
          previewActivity(limit: 10, offset: 0, sortOrder: "newest_first", scenario: "sample_timeline") {
            scenario
            sortOrder
            totalCount
            isSynthetic
            isReadOnlyPreview
            items {
              id
              actionKind
              currency
              isSynthetic
              isNonTransactional
            }
          }
          validateDebtEntryDraftPreview(label: $draftLabel, amountPaise: $draftPaise, dueDate: $draftDate, currency: "INR") {
            isValid
            label
            currency
            amountPaise
            formattedAmount
            dueDate
            dueDateDisplay
            isDateUnknown
            isOverdue
            isSynthetic
            isReadOnlyPreview
            isNonTransactional
            boundaryNotice
            errors {
              field
              code
              message
            }
          }
          previewPayoffSummary(scenario: "sample_aggregate", includeDrafts: true, referenceDate: $referenceDate) {
            currency
            totalOutstandingPaise
            formattedTotalOutstanding
            totalDraftCount
            totalSourceCount
            totalCombinedCount
            projectionStatus
            projectedDebtFreeDate
            aprStatus
            creditScoreStatus
            bureauScoreStatus
            strategyRecommendation
            isSynthetic
            isReadOnlyPreview
            provenanceStatus
          }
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
              helpWiringNotice
            }
            sessionExpiryNotices {
              bannerTitle
              noRevocationClaim
            }
          }
          previewConsentDisclosures(category: $consentCategory) {
            categories {
              category
              label
              defaultState
              isNonBlocking
              storageScope
              notice
            }
            boundaryNotices {
              toggleDoesNotImplyBankPermission
              decliningNeverBlocksBrowsing
              noTelemetryActivated
              defaultOffExplanation
            }
          }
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
          previewPaymentSchedule(
            strategy: $strategy,
            extraMonthlyPaymentPaise: $extraMonthlyPaymentPaise,
            limit: 120,
            offset: 0,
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
          previewPayoffStrategies(
            extraMonthlyPaymentPaise: $extraMonthlyPaymentPaise,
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
          previewInterestSavings(
            extraMonthlyPaymentPaise: $extraMonthlyPaymentPaise,
            strategy: $strategy,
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

    private const string IntrospectionSchemaQuery = """
        query IntrospectPayoffStrategySchema {
          __schema {
            queryType { name }
            mutationType { name }
            subscriptionType { name }
            types {
              name
              kind
              fields {
                name
                args {
                  name
                  defaultValue
                  type {
                    kind
                    name
                    ofType {
                      kind
                      name
                      ofType {
                        kind
                        name
                        ofType {
                          kind
                          name
                        }
                      }
                    }
                  }
                }
                type {
                  kind
                  name
                  ofType {
                    kind
                    name
                    ofType {
                      kind
                      name
                      ofType {
                        kind
                        name
                      }
                    }
                  }
                }
              }
            }
          }
        }
        """;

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

    private static readonly string[] ForbiddenSurfaceTokens =
    [
        "mutation", "subscription", "auth", "login", "otp", "token", "session",
        "consent", "provider", "bank", "account", "payment", "pay", "debt",
        "upload", "import", "admin", "user", "delete", "create", "update",
        "write", "schedule", "password", "secret"
    ];

    private static readonly HashSet<string> ApprovedSurfaceExceptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "validateDebtEntryDraftPreview",
        "previewPayoffSummary",
        "PreviewPayoffSummaryResult",
        "projectedDebtFreeDate",
        "projectedDebtFreeDateDisplay",
        "previewAccountCapabilities",
        "PreviewAccountCapabilities",
        "AccountBoundaryNotices",
        "AccountSessionExpiryNotices",
        "sessionStatus",
        "authFlowAvailable",
        "sessionExpiryNotices",
        "sessionLabel",
        "loginUnavailableMessage",
        "authFlowBlockedMessage",
        "previewConsentDisclosures",
        "PreviewConsentDisclosures",
        "ConsentCategoryDisclosure",
        "ConsentBoundaryNotices",
        "toggleDoesNotImplyBankPermission",
        "actionBlockedConsentOff",
        "previewPaymentSchedule",
        "PreviewPaymentScheduleResult",
        "PaymentScheduleInstallment",
        "extraMonthlyPaymentPaise",
        "debtFreeDate",
        "previewPayoffStrategies",
        "PreviewPayoffStrategiesResult",
        "PayoffStrategyOutcome",
        "payoffMonths",
        "previewInterestSavings",
        "PreviewInterestSavingsResult",
        "baselinePayoffMonths",
        "baselineDebtFreeDate",
        "acceleratedPayoffMonths",
        "acceleratedDebtFreeDate"
    };

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingThrowingPaymentScheduleRead : IPreviewPaymentScheduleRead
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

    private sealed class CountingThrowingPayoffStrategiesRead : IPreviewPayoffStrategiesRead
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

    private (HttpClient Client, Uri BaseAddress, WebApplicationFactory<Program> Factory) CreateLoopbackClient(
        string? environmentName = null,
        Action<IServiceCollection>? configureServices = null)
    {
        if (string.IsNullOrEmpty(environmentName) && configureServices is null)
        {
            Assert.Equal("http", _fixture.BaseAddress.Scheme);
            Assert.Equal("127.0.0.1", _fixture.BaseAddress.Host);
            Assert.True(IPAddress.TryParse(_fixture.BaseAddress.Host, out var fixedIp) && IPAddress.IsLoopback(fixedIp));
            Assert.True(_fixture.BaseAddress.Port > 0);
            return (_fixture.Client, _fixture.BaseAddress, _fixture.Factory);
        }

        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                if (!string.IsNullOrEmpty(environmentName))
                {
                    builder.UseEnvironment(environmentName);
                }

                builder.UseSetting("urls", "http://127.0.0.1:0");
                if (configureServices is not null)
                {
                    builder.ConfigureServices(configureServices);
                }
            });

        factory.UseKestrel();
        _disposables.Add(factory);

        var client = factory.CreateClient();
        _disposables.Add(client);

        var address = Assert.Single(
            factory.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses);
        var uri = new Uri(address);
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("127.0.0.1", uri.Host);
        Assert.True(IPAddress.TryParse(uri.Host, out var ip) && IPAddress.IsLoopback(ip));
        Assert.True(uri.Port > 0);
        return (client, uri, factory);
    }

    private static string FindContractPath()
    {
        var candidate = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_PAYOFF_STRATEGIES_CONTRACT.json");
        return File.Exists(candidate) ? candidate : throw new FileNotFoundException("Bundled preview contract missing.", candidate);
    }

    private static async Task<(HttpResponseMessage Response, string RawBody, JsonDocument Document)> PostGraphQLAsync(
        HttpClient client,
        string query,
        object? variables = null,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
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

    private static void AttachForgedAuthMetadata(HttpRequestMessage request, string origin = "https://attacker.example")
    {
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("Referer", "https://attacker.example/oauth-steal");
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer forged-jwt-token-999");
        request.Headers.TryAddWithoutValidation("Cookie", "__Host-debtfree_session=forged-session-token; access_token=forged-access-token; consent=analytics:true");
        request.Headers.TryAddWithoutValidation("X-CSRF-Token", "forged-csrf-token");
        request.Headers.TryAddWithoutValidation("x-app-slug", "debt-free");
        request.Headers.TryAddWithoutValidation("x-client-platform", "mobile_app");
        request.Headers.TryAddWithoutValidation("x-device-id", "forged-device-001");
        request.Headers.TryAddWithoutValidation("x-user-id", "forged-user-id-999");
        request.Headers.TryAddWithoutValidation("x-tenant-id", "forged-tenant-999");
        request.Headers.TryAddWithoutValidation("x-linked-account-id", "forged-account-999");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Host", "attacker.example");
    }

    private static void AssertNoCorsOrCookieHeaders(HttpResponseMessage response)
    {
        var presentHeaders = response.Headers
            .Select(h => h.Key)
            .Concat(response.Content.Headers.Select(h => h.Key))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var header in ForbiddenCorsAndCookieHeaders)
        {
            Assert.False(presentHeaders.Contains(header), $"Unexpected security-sensitive response header present: {header}");
        }
    }

    private static void AssertZeroCredentialAndBankBrandExposure(string rawBody)
    {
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
            "forged-jwt-token",
            "forged-session-token",
            "forged-access-token",
            "forged-user-id",
            "forged-account",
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

    private static string FormatHotChocolateType(IType type)
    {
        return type switch
        {
            NonNullType nonNull => $"{FormatHotChocolateType(nonNull.NullableType())}!",
            ListType list => $"[{FormatHotChocolateType(list.ElementType)}]",
            INamedType named => named.Name,
            _ => throw new InvalidOperationException($"Unsupported GraphQL type: {type}")
        };
    }

    private static string FormatIntrospectionType(JsonElement type)
    {
        var kind = type.GetProperty("kind").GetString();
        return kind switch
        {
            "NON_NULL" => $"{FormatIntrospectionType(type.GetProperty("ofType"))}!",
            "LIST" => $"[{FormatIntrospectionType(type.GetProperty("ofType"))}]",
            _ => type.GetProperty("name").GetString()!
        };
    }

    private static Dictionary<string, Dictionary<string, string>> ParseContractSchemaTypes(JsonElement schemaDefinition)
    {
        var parsed = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var typeDefElement in schemaDefinition.GetProperty("types").EnumerateArray())
        {
            var rawBlock = typeDefElement.GetString()!;
            var lines = rawBlock.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var header = lines[0];
            Assert.StartsWith("type ", header, StringComparison.Ordinal);
            var typeName = header["type ".Length..].TrimEnd('{', ' ').Trim();
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var line in lines.Skip(1))
            {
                if (line == "}")
                {
                    continue;
                }

                var colonIndex = line.IndexOf(':', StringComparison.Ordinal);
                Assert.True(colonIndex > 0, $"Invalid contract SDL field line: {line}");
                var fieldName = line[..colonIndex].Trim();
                var fieldType = line[(colonIndex + 1)..].Trim();
                fields[fieldName] = fieldType;
            }

            parsed[typeName] = fields;
        }

        return parsed;
    }

    private static void AssertJsonDeepEquals(JsonElement expected, JsonElement actual, string path = "$")
    {
        Assert.Equal(expected.ValueKind, actual.ValueKind);
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                var expectedProps = expected.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
                var actualProps = actual.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
                Assert.Equal(
                    expectedProps.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                    actualProps.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
                foreach (var (name, value) in expectedProps)
                {
                    AssertJsonDeepEquals(value, actualProps[name], $"{path}.{name}");
                }
                break;

            case JsonValueKind.Array:
                var expectedItems = expected.EnumerateArray().ToList();
                var actualItems = actual.EnumerateArray().ToList();
                Assert.Equal(expectedItems.Count, actualItems.Count);
                for (var i = 0; i < expectedItems.Count; i++)
                {
                    AssertJsonDeepEquals(expectedItems[i], actualItems[i], $"{path}[{i}]");
                }
                break;

            default:
                Assert.Equal(expected.ToString(), actual.ToString());
                break;
        }
    }

    private static void AssertScheduleMathematicalInvariants(JsonElement schedule)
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
            Assert.Equal(i + 1, inst.GetProperty("installmentNumber").GetInt32());

            var dueDateText = inst.GetProperty("dueDate").GetString()!;
            Assert.EndsWith("-05", dueDateText, StringComparison.Ordinal);
            Assert.True(DateOnly.TryParseExact(dueDateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dueDate));
            if (prevDueDate.HasValue)
            {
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
    public async Task ContractParity_ExecutionBoundary_MatchesLocalLoopbackAndPendingGates()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var boundary = contractDoc.RootElement.GetProperty("executionBoundary");

        Assert.Equal("local_synthetic_read_only_loopback", boundary.GetProperty("mode").GetString());
        Assert.Equal("/graphql", boundary.GetProperty("endpointPath").GetString());
        Assert.True(boundary.GetProperty("loopbackOnly").GetBoolean());
        Assert.Equal("http://127.0.0.1:5089", boundary.GetProperty("defaultBindAddress").GetString());
        Assert.Equal(LocalOnlyHost.MaxRequestBodyBytes, boundary.GetProperty("maxRequestBodyBytes").GetInt32());
        Assert.False(boundary.GetProperty("mutationsAllowed").GetBoolean());
        Assert.False(boundary.GetProperty("subscriptionsAllowed").GetBoolean());
        Assert.False(boundary.GetProperty("liveAuthActive").GetBoolean());
        Assert.False(boundary.GetProperty("persistenceActive").GetBoolean());
        Assert.False(boundary.GetProperty("externalProvidersActive").GetBoolean());
        Assert.False(boundary.GetProperty("humanGatesApproved").GetBoolean());

        var pendingGates = boundary.GetProperty("pendingHumanGates").EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], pendingGates);
        Assert.Equal(PreviewPayoffStrategyConstants.PreservedDeliveryGates.ToArray(), pendingGates);

        var (_, uri, _) = CreateLoopbackClient();
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("127.0.0.1", uri.Host);
    }

    [Fact]
    public async Task ContractParity_LiveSchemaAndHttpIntrospection_MatchDFBE037ContractDefinition()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contract = contractDoc.RootElement;

        var expectedSchemaTypes = ParseContractSchemaTypes(contract.GetProperty("graphqlSchemaDefinition"));
        Assert.Equal(
            ["PaymentScheduleInstallment", "PayoffStrategyOutcome", "PreviewInterestSavingsResult", "PreviewPaymentScheduleResult", "PreviewPayoffStrategiesResult"],
            expectedSchemaTypes.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        var (client, _, factory) = CreateLoopbackClient();

        // 1. Hot Chocolate compiled schema parity
        var executor = await factory.Services.GetRequiredService<IRequestExecutorResolver>().GetRequestExecutorAsync();
        var schema = executor.Schema;
        Assert.Null(schema.MutationType);
        Assert.Null(schema.SubscriptionType);

        var liveObjectTypes = schema.Types
            .OfType<IObjectType>()
            .Where(t => !t.Name.StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(t => t.Name, StringComparer.Ordinal);

        var queryType = liveObjectTypes["Query"];
        var contractQueries = contract.GetProperty("queries");

        foreach (var queryName in new[] { "previewPaymentSchedule", "previewPayoffStrategies", "previewInterestSavings" })
        {
            var contractQuerySpec = contractQueries.GetProperty(queryName);
            var liveField = queryType.Fields[queryName];
            Assert.Equal(contractQuerySpec.GetProperty("returnType").GetString(), FormatHotChocolateType(liveField.Type));

            var expectedArgs = contractQuerySpec.GetProperty("arguments").EnumerateObject()
                .Select(a => a.Name)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();
            var liveArgs = liveField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(expectedArgs, liveArgs);
        }

        // 2. Live HTTP introspection parity
        var (response, rawBody, introspectionDoc) = await PostGraphQLAsync(client, IntrospectionSchemaQuery);
        using (response)
        using (introspectionDoc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            AssertNoCorsOrCookieHeaders(response);
            Assert.False(introspectionDoc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(rawBody);

            var schemaJson = introspectionDoc.RootElement.GetProperty("data").GetProperty("__schema");
            Assert.Equal("Query", schemaJson.GetProperty("queryType").GetProperty("name").GetString());
            Assert.Equal(JsonValueKind.Null, schemaJson.GetProperty("mutationType").ValueKind);
            Assert.Equal(JsonValueKind.Null, schemaJson.GetProperty("subscriptionType").ValueKind);

            var introspectionObjects = schemaJson.GetProperty("types").EnumerateArray()
                .Where(t => string.Equals(t.GetProperty("kind").GetString(), "OBJECT", StringComparison.Ordinal))
                .Where(t => !(t.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
                .ToDictionary(t => t.GetProperty("name").GetString()!, StringComparer.Ordinal);

            // Verify Query field argument types and return types via HTTP introspection
            var introspectedQueryFields = introspectionObjects["Query"].GetProperty("fields").EnumerateArray()
                .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
            foreach (var queryName in new[] { "previewPaymentSchedule", "previewPayoffStrategies", "previewInterestSavings" })
            {
                var spec = contractQueries.GetProperty(queryName);
                var introspectedField = introspectedQueryFields[queryName];
                Assert.Equal(spec.GetProperty("returnType").GetString(), FormatIntrospectionType(introspectedField.GetProperty("type")));

                var introspectedArgMap = introspectedField.GetProperty("args").EnumerateArray()
                    .ToDictionary(a => a.GetProperty("name").GetString()!, StringComparer.Ordinal);
                foreach (var argProp in spec.GetProperty("arguments").EnumerateObject())
                {
                    Assert.True(introspectedArgMap.ContainsKey(argProp.Name), $"Missing introspected arg '{argProp.Name}' on '{queryName}'.");
                    Assert.Equal(
                        argProp.Value.GetProperty("type").GetString(),
                        FormatIntrospectionType(introspectedArgMap[argProp.Name].GetProperty("type")));
                }
            }

            foreach (var (typeName, expectedFields) in expectedSchemaTypes)
            {
                Assert.Contains(typeName, liveObjectTypes.Keys);
                Assert.Contains(typeName, introspectionObjects.Keys);

                var liveFields = liveObjectTypes[typeName].Fields
                    .Where(f => !f.IsIntrospectionField)
                    .ToDictionary(f => f.Name, f => FormatHotChocolateType(f.Type), StringComparer.Ordinal);

                var introspectedFields = introspectionObjects[typeName].GetProperty("fields").EnumerateArray()
                    .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
                    .ToDictionary(
                        f => f.GetProperty("name").GetString()!,
                        f => FormatIntrospectionType(f.GetProperty("type")),
                        StringComparer.Ordinal);

                Assert.Equal(
                    expectedFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                    liveFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
                Assert.Equal(
                    expectedFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                    introspectedFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

                foreach (var (fieldName, expectedType) in expectedFields)
                {
                    Assert.Equal(expectedType, liveFields[fieldName]);
                    Assert.Equal(expectedType, introspectedFields[fieldName]);
                }
            }

            // Enforce forbidden surface tokens across all non-whitelisted schema elements
            foreach (var (typeName, objType) in liveObjectTypes)
            {
                if (!ApprovedSurfaceExceptions.Contains(typeName))
                {
                    foreach (var token in ForbiddenSurfaceTokens)
                    {
                        Assert.False(typeName.Contains(token, StringComparison.OrdinalIgnoreCase),
                            $"Forbidden token '{token}' found in type '{typeName}'.");
                    }
                }

                foreach (var field in objType.Fields.Where(f => !f.IsIntrospectionField))
                {
                    if (!ApprovedSurfaceExceptions.Contains(field.Name))
                    {
                        foreach (var token in ForbiddenSurfaceTokens)
                        {
                            Assert.False(field.Name.Contains(token, StringComparison.OrdinalIgnoreCase),
                                $"Forbidden token '{token}' found in field '{typeName}.{field.Name}'.");
                        }
                    }

                    foreach (var arg in field.Arguments)
                    {
                        if (!ApprovedSurfaceExceptions.Contains(arg.Name))
                        {
                            foreach (var token in ForbiddenSurfaceTokens)
                            {
                                Assert.False(arg.Name.Contains(token, StringComparison.OrdinalIgnoreCase),
                                    $"Forbidden token '{token}' found in arg '{typeName}.{field.Name}({arg.Name})'.");
                            }
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public async Task Loopback_DFBE037ContractQueryExamples_MatchLiveHttpResponsesExactJson()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var examples = contractDoc.RootElement.GetProperty("queryExamples").EnumerateArray().ToList();
        Assert.Equal(3, examples.Count);

        var (client, _, _) = CreateLoopbackClient();

        foreach (var example in examples)
        {
            var exampleName = example.GetProperty("name").GetString()!;
            var query = example.GetProperty("query").GetString()!;
            var expectedData = example.GetProperty("expectedResponse").GetProperty("data");

            var (response, rawBody, doc) = await PostGraphQLAsync(client, query);
            using (response)
            using (doc)
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                AssertNoCorsOrCookieHeaders(response);
                Assert.False(doc.RootElement.TryGetProperty("errors", out _), $"Unexpected error for {exampleName}: {rawBody}");
                AssertZeroCredentialAndBankBrandExposure(rawBody);

                AssertJsonDeepEquals(expectedData, doc.RootElement.GetProperty("data"), exampleName);
            }
        }
    }

    [Theory]
    [InlineData("0", "2026-11-18")]
    [InlineData("500000", "2026-12-20")]
    [InlineData("999999999999999999", "2100-12-15")]
    public async Task Loopback_MathematicalConservationAndCrossQueryParity_HoldAcrossStrategiesAndPaiseBounds(
        string extraMonthlyPaymentPaise,
        string referenceDate)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (snowResp, snowBody, snowDoc) = await PostGraphQLAsync(client, PaymentScheduleQuery, new
        {
            strategy = "snowball",
            extraMonthlyPaymentPaise,
            limit = 120,
            offset = 0,
            referenceDate
        });
        var (avResp, avBody, avDoc) = await PostGraphQLAsync(client, PaymentScheduleQuery, new
        {
            strategy = "avalanche",
            extraMonthlyPaymentPaise,
            limit = 120,
            offset = 0,
            referenceDate
        });
        var (stratResp, stratBody, stratDoc) = await PostGraphQLAsync(client, PayoffStrategiesQuery, new
        {
            extraMonthlyPaymentPaise,
            referenceDate
        });
        var (savSnowResp, savSnowBody, savSnowDoc) = await PostGraphQLAsync(client, InterestSavingsQuery, new
        {
            extraMonthlyPaymentPaise,
            strategy = "snowball",
            referenceDate
        });
        var (savAvResp, savAvBody, savAvDoc) = await PostGraphQLAsync(client, InterestSavingsQuery, new
        {
            extraMonthlyPaymentPaise,
            strategy = "avalanche",
            referenceDate
        });

        using (snowResp)
        using (snowDoc)
        using (avResp)
        using (avDoc)
        using (stratResp)
        using (stratDoc)
        using (savSnowResp)
        using (savSnowDoc)
        using (savAvResp)
        using (savAvDoc)
        {
            AssertNoCorsOrCookieHeaders(snowResp);
            AssertNoCorsOrCookieHeaders(avResp);
            AssertNoCorsOrCookieHeaders(stratResp);
            AssertNoCorsOrCookieHeaders(savSnowResp);
            AssertNoCorsOrCookieHeaders(savAvResp);

            AssertZeroCredentialAndBankBrandExposure(snowBody);
            AssertZeroCredentialAndBankBrandExposure(avBody);
            AssertZeroCredentialAndBankBrandExposure(stratBody);
            AssertZeroCredentialAndBankBrandExposure(savSnowBody);
            AssertZeroCredentialAndBankBrandExposure(savAvBody);

            var snowSchedule = snowDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            var avSchedule = avDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
            AssertScheduleMathematicalInvariants(snowSchedule);
            AssertScheduleMathematicalInvariants(avSchedule);

            var strategies = stratDoc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies");
            var snowOutcome = strategies.GetProperty("snowball");
            var avOutcome = strategies.GetProperty("avalanche");

            // Schedule totals match side-by-side strategy outcomes identically
            Assert.Equal(snowSchedule.GetProperty("totalCount").GetInt32(), snowOutcome.GetProperty("payoffMonths").GetInt32());
            Assert.Equal(snowSchedule.GetProperty("totalInterestPaise").GetString(), snowOutcome.GetProperty("totalInterestPaise").GetString());
            Assert.Equal(snowSchedule.GetProperty("totalPrincipalPaise").GetString(), snowOutcome.GetProperty("totalPrincipalPaise").GetString());
            Assert.Equal(snowSchedule.GetProperty("totalPaidPaise").GetString(), snowOutcome.GetProperty("totalPaidPaise").GetString());
            Assert.Equal(snowSchedule.GetProperty("debtFreeDate").GetString(), snowOutcome.GetProperty("debtFreeDate").GetString());

            Assert.Equal(avSchedule.GetProperty("totalCount").GetInt32(), avOutcome.GetProperty("payoffMonths").GetInt32());
            Assert.Equal(avSchedule.GetProperty("totalInterestPaise").GetString(), avOutcome.GetProperty("totalInterestPaise").GetString());
            Assert.Equal(avSchedule.GetProperty("totalPrincipalPaise").GetString(), avOutcome.GetProperty("totalPrincipalPaise").GetString());
            Assert.Equal(avSchedule.GetProperty("totalPaidPaise").GetString(), avOutcome.GetProperty("totalPaidPaise").GetString());
            Assert.Equal(avSchedule.GetProperty("debtFreeDate").GetString(), avOutcome.GetProperty("debtFreeDate").GetString());

            var snowInt = BigInteger.Parse(snowOutcome.GetProperty("totalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
            var avInt = BigInteger.Parse(avOutcome.GetProperty("totalInterestPaise").GetString()!, CultureInfo.InvariantCulture);
            Assert.True(avInt <= snowInt);
            Assert.Equal(
                BigInteger.Abs(snowInt - avInt).ToString(CultureInfo.InvariantCulture),
                strategies.GetProperty("interestDifferencePaise").GetString());
            Assert.Equal(
                Math.Abs(snowOutcome.GetProperty("payoffMonths").GetInt32() - avOutcome.GetProperty("payoffMonths").GetInt32()),
                strategies.GetProperty("monthsDifference").GetInt32());

            // Savings queries match accelerated strategy metrics
            var savSnow = savSnowDoc.RootElement.GetProperty("data").GetProperty("previewInterestSavings");
            var savAv = savAvDoc.RootElement.GetProperty("data").GetProperty("previewInterestSavings");
            Assert.Equal(snowOutcome.GetProperty("payoffMonths").GetInt32(), savSnow.GetProperty("acceleratedPayoffMonths").GetInt32());
            Assert.Equal(snowOutcome.GetProperty("totalInterestPaise").GetString(), savSnow.GetProperty("acceleratedTotalInterestPaise").GetString());
            Assert.Equal(snowOutcome.GetProperty("debtFreeDate").GetString(), savSnow.GetProperty("acceleratedDebtFreeDate").GetString());

            Assert.Equal(avOutcome.GetProperty("payoffMonths").GetInt32(), savAv.GetProperty("acceleratedPayoffMonths").GetInt32());
            Assert.Equal(avOutcome.GetProperty("totalInterestPaise").GetString(), savAv.GetProperty("acceleratedTotalInterestPaise").GetString());
            Assert.Equal(avOutcome.GetProperty("debtFreeDate").GetString(), savAv.GetProperty("acceleratedDebtFreeDate").GetString());
        }
    }

    [Theory]
    [InlineData("mutation { savePaymentSchedule(strategy: \"avalanche\") { currency } }")]
    [InlineData("mutation { executeDebtPayoff(extraMonthlyPaymentPaise: \"500000\") { totalPaidPaise } }")]
    [InlineData("mutation { persistPayoffPlan(strategy: \"snowball\") { debtFreeDate } }")]
    [InlineData("mutation { previewPaymentSchedule { currency } }")]
    [InlineData("mutation { previewPayoffStrategies { currency } }")]
    [InlineData("mutation { previewInterestSavings { currency } }")]
    [InlineData("subscription { previewPaymentSchedule { currency } }")]
    [InlineData("subscription { previewPayoffStrategies { currency } }")]
    [InlineData("subscription { previewInterestSavings { currency } }")]
    public async Task Security_ForbiddenMutationsAndSubscriptions_RejectedOverLoopback(string disallowedOperation)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (response, rawBody, doc) = await PostGraphQLAsync(client, disallowedOperation);
        using (response)
        using (doc)
        {
            AssertNoCorsOrCookieHeaders(response);
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
        }
    }

    [Theory]
    [InlineData("https://attacker.example")]
    [InlineData("http://evil.localhost:3000")]
    [InlineData("null")]
    public async Task Security_ForgedAuthTokensAndHostileOrigins_RejectedWithoutElevationOrCookies(string origin)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (postResponse, postBody, postDoc) = await PostGraphQLAsync(
            client,
            PayoffStrategiesQuery,
            new { extraMonthlyPaymentPaise = "0", referenceDate = "2026-11-18" },
            request => AttachForgedAuthMetadata(request, origin));

        using (postResponse)
        using (postDoc)
        {
            Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
            AssertNoCorsOrCookieHeaders(postResponse);
            AssertZeroCredentialAndBankBrandExposure(postBody);
            Assert.False(postDoc.RootElement.TryGetProperty("errors", out _));

            var data = postDoc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies");
            Assert.True(data.GetProperty("isSynthetic").GetBoolean());
            Assert.False(data.GetProperty("isVerifiedSource").GetBoolean());
            Assert.True(data.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal("synthetic_preview", data.GetProperty("provenanceStatus").GetString());
            Assert.Equal("18237", data.GetProperty("interestDifferencePaise").GetString());
        }

        // Verify HTTP GET ignores forged auth/origin/cookie headers
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var getQuery = Uri.EscapeDataString(
            "{ previewPaymentSchedule(limit: 1) { currency totalCount isSynthetic isVerifiedSource } previewPayoffStrategies { interestDifferencePaise isSynthetic } previewInterestSavings(extraMonthlyPaymentPaise: \"500000\") { totalInterestSavedPaise monthsSaved isSynthetic } }");
        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/graphql?query={getQuery}");
        AttachForgedAuthMetadata(getRequest, origin);

        using var getResponse = await client.SendAsync(getRequest, cts.Token);
        var getBody = await getResponse.Content.ReadAsStringAsync(cts.Token);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        AssertNoCorsOrCookieHeaders(getResponse);
        AssertZeroCredentialAndBankBrandExposure(getBody);

        using var getDoc = JsonDocument.Parse(getBody);
        Assert.False(getDoc.RootElement.TryGetProperty("errors", out _));
        var getData = getDoc.RootElement.GetProperty("data");
        Assert.Equal(17, getData.GetProperty("previewPaymentSchedule").GetProperty("totalCount").GetInt32());
        Assert.True(getData.GetProperty("previewPaymentSchedule").GetProperty("isSynthetic").GetBoolean());
        Assert.False(getData.GetProperty("previewPaymentSchedule").GetProperty("isVerifiedSource").GetBoolean());
        Assert.Equal("18237", getData.GetProperty("previewPayoffStrategies").GetProperty("interestDifferencePaise").GetString());
        Assert.Equal("1523954", getData.GetProperty("previewInterestSavings").GetProperty("totalInterestSavedPaise").GetString());

        // Verify OPTIONS preflight never grants credentialed CORS
        using var optionsRequest = new HttpRequestMessage(HttpMethod.Options, "/graphql");
        optionsRequest.Headers.TryAddWithoutValidation("Origin", origin);
        optionsRequest.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
        optionsRequest.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization,content-type");

        using var optionsResponse = await client.SendAsync(optionsRequest, cts.Token);
        AssertNoCorsOrCookieHeaders(optionsResponse);
    }

    [Theory]
    [InlineData("{ previewPaymentSchedule(token: \"Bearer forged\") { currency } }")]
    [InlineData("{ previewPaymentSchedule(accessToken: \"forged\") { currency } }")]
    [InlineData("{ previewPaymentSchedule(userId: \"forged\") { currency } }")]
    [InlineData("{ previewPaymentSchedule(persist: true) { currency } }")]
    [InlineData("{ previewPaymentSchedule { session token accessToken jwtToken refreshToken password secretKey } }")]
    [InlineData("{ previewPayoffStrategies(token: \"Bearer forged\") { currency } }")]
    [InlineData("{ previewPayoffStrategies(userId: \"forged\") { currency } }")]
    [InlineData("{ previewPayoffStrategies(persist: true) { currency } }")]
    [InlineData("{ previewPayoffStrategies { session token accessToken jwtToken } }")]
    [InlineData("{ previewInterestSavings(token: \"Bearer forged\") { currency } }")]
    [InlineData("{ previewInterestSavings(userId: \"forged\") { currency } }")]
    [InlineData("{ previewInterestSavings(persist: true) { currency } }")]
    [InlineData("{ previewInterestSavings { session token accessToken jwtToken } }")]
    public async Task Security_ForbiddenAuthTokenArgsAndFields_Rejected(string rejectedQuery)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (response, rawBody, doc) = await PostGraphQLAsync(client, rejectedQuery);
        using (response)
        using (doc)
        {
            AssertNoCorsOrCookieHeaders(response);
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
        }
    }

    [Fact]
    public async Task ContractParity_ValidationErrorCodes_MatchDFBE037ContractWithoutEchoingHostileInputs()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contractErrors = contractDoc.RootElement.GetProperty("validationErrorCodes").EnumerateArray()
            .ToDictionary(
                e => e.GetProperty("code").GetString()!,
                e => (Field: e.GetProperty("field").GetString()!, Message: e.GetProperty("message").GetString()!),
                StringComparer.Ordinal);

        Assert.Equal(
            ["INVALID_CALENDAR_DATE", "INVALID_LIMIT", "INVALID_OFFSET", "INVALID_PAISE_AMOUNT", "INVALID_STRATEGY"],
            contractErrors.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        var (client, _, _) = CreateLoopbackClient();

        var cases = new (string Query, object Variables, string ExpectedCode, string HostileInput)[]
        {
            (PaymentScheduleQuery, new { strategy = "hybrid" }, "INVALID_STRATEGY", "hybrid"),
            (PaymentScheduleQuery, new { strategy = "jwt_token" }, "INVALID_STRATEGY", "jwt_token"),
            (PaymentScheduleQuery, new { strategy = "hdfc" }, "INVALID_STRATEGY", "hdfc"),
            (PaymentScheduleQuery, new { extraMonthlyPaymentPaise = "-500" }, "INVALID_PAISE_AMOUNT", "-500"),
            (PaymentScheduleQuery, new { extraMonthlyPaymentPaise = "0100" }, "INVALID_PAISE_AMOUNT", "0100"),
            (PaymentScheduleQuery, new { extraMonthlyPaymentPaise = "10.50" }, "INVALID_PAISE_AMOUNT", "10.50"),
            (PaymentScheduleQuery, new { extraMonthlyPaymentPaise = "1000000000000000000" }, "INVALID_PAISE_AMOUNT", "1000000000000000000"),
            (PaymentScheduleQuery, new { referenceDate = "2026-02-30" }, "INVALID_CALENDAR_DATE", "2026-02-30"),
            (PaymentScheduleQuery, new { referenceDate = "2026/10/01" }, "INVALID_CALENDAR_DATE", "2026/10/01"),
            (PaymentScheduleQuery, new { referenceDate = "1899-12-31" }, "INVALID_CALENDAR_DATE", "1899-12-31"),
            (PaymentScheduleQuery, new { limit = 0 }, "INVALID_LIMIT", "0"),
            (PaymentScheduleQuery, new { limit = 121 }, "INVALID_LIMIT", "121"),
            (PaymentScheduleQuery, new { offset = -1 }, "INVALID_OFFSET", "-1"),
            (PaymentScheduleQuery, new { offset = 1001 }, "INVALID_OFFSET", "1001"),
            (PayoffStrategiesQuery, new { extraMonthlyPaymentPaise = "-1" }, "INVALID_PAISE_AMOUNT", "-1"),
            (PayoffStrategiesQuery, new { referenceDate = "2026-13-45" }, "INVALID_CALENDAR_DATE", "2026-13-45"),
            (InterestSavingsQuery, new { strategy = "AVALANCHE" }, "INVALID_STRATEGY", "AVALANCHE"),
            (InterestSavingsQuery, new { extraMonthlyPaymentPaise = "12.34" }, "INVALID_PAISE_AMOUNT", "12.34"),
            (InterestSavingsQuery, new { referenceDate = "2101-01-01" }, "INVALID_CALENDAR_DATE", "2101-01-01")
        };

        foreach (var testCase in cases)
        {
            var (response, rawBody, doc) = await PostGraphQLAsync(client, testCase.Query, testCase.Variables);
            using (response)
            using (doc)
            {
                AssertNoCorsOrCookieHeaders(response);
                AssertZeroCredentialAndBankBrandExposure(rawBody);
                Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
                var error = Assert.Single(errors.EnumerateArray());
                var extensions = error.GetProperty("extensions");

                var expected = contractErrors[testCase.ExpectedCode];
                Assert.Equal(testCase.ExpectedCode, extensions.GetProperty("code").GetString());
                Assert.Equal(expected.Field, extensions.GetProperty("field").GetString());
                var message = error.GetProperty("message").GetString()!;
                Assert.Equal(expected.Message, message);
                Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(message));
                if (testCase.HostileInput.Length > 2)
                {
                    var comparison = string.Equals(testCase.HostileInput, "AVALANCHE", StringComparison.Ordinal)
                        ? StringComparison.Ordinal
                        : StringComparison.OrdinalIgnoreCase;
                    Assert.DoesNotContain(testCase.HostileInput, message, comparison);
                }
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Production")]
    public async Task Security_ServiceExceptionsAndOversizedPayload_RedactedUnder500(string? environmentName)
    {
        var scheduleReader = new CountingThrowingPaymentScheduleRead();
        var strategiesReader = new CountingThrowingPayoffStrategiesRead();
        var (throwingClient, _, _) = CreateLoopbackClient(environmentName, services =>
        {
            var scheduleDesc = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPaymentScheduleRead));
            if (scheduleDesc is not null) services.Remove(scheduleDesc);
            services.AddSingleton<IPreviewPaymentScheduleRead>(scheduleReader);

            var stratDesc = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPayoffStrategiesRead));
            if (stratDesc is not null) services.Remove(stratDesc);
            services.AddSingleton<IPreviewPayoffStrategiesRead>(strategiesReader);
        });

        foreach (var q in new[]
        {
            "{ previewPaymentSchedule { currency } }",
            "{ previewPayoffStrategies { currency } }",
            "{ previewInterestSavings { currency } }"
        })
        {
            var (resp, body, doc) = await PostGraphQLAsync(throwingClient, q);
            using (resp)
            using (doc)
            {
                AssertNoCorsOrCookieHeaders(resp);
                AssertZeroCredentialAndBankBrandExposure(body);
                Assert.DoesNotContain(Sentinel, body, StringComparison.Ordinal);
                Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
                Assert.NotEmpty(errors.EnumerateArray());
            }
        }

        Assert.Equal(1, scheduleReader.Invocations);
        Assert.Equal(2, strategiesReader.Invocations);

        var (healthyClient, _, _) = CreateLoopbackClient(environmentName);
        var hugePaise = new string('9', LocalOnlyHost.MaxRequestBodyBytes + 1024);
        var oversizedResponse = await healthyClient.PostAsJsonAsync(
            "/graphql",
            new { query = PayoffStrategiesQuery, variables = new { extraMonthlyPaymentPaise = hugePaise } });
        var oversizedBody = await oversizedResponse.Content.ReadAsStringAsync();
        Assert.True((int)oversizedResponse.StatusCode < 500, $"Expected non-500 status: {oversizedResponse.StatusCode}");
        AssertNoCorsOrCookieHeaders(oversizedResponse);
        Assert.DoesNotContain("StackTrace", oversizedBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", oversizedBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SyntheticProvenance_AndG0ToG5DeliveryGates_PreservedAcrossContractDomainAndHttp()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var invariants = contractDoc.RootElement.GetProperty("syntheticProvenanceAndSecurityInvariants");

        var expectedProvenance = invariants.GetProperty("immutableSyntheticProvenance");
        Assert.Equal(expectedProvenance.GetProperty("isSynthetic").GetBoolean(), PreviewPayoffStrategyRead.DefaultProvenance.IsSynthetic);
        Assert.Equal(expectedProvenance.GetProperty("isVerifiedSource").GetBoolean(), PreviewPayoffStrategyRead.DefaultProvenance.IsVerifiedSource);
        Assert.Equal(expectedProvenance.GetProperty("provenanceStatus").GetString(), PreviewPayoffStrategyRead.DefaultProvenance.ProvenanceStatus);
        Assert.Equal(expectedProvenance.GetProperty("isReadOnlyPreview").GetBoolean(), PreviewPayoffStrategyRead.DefaultProvenance.IsReadOnlyPreview);
        Assert.Equal(expectedProvenance.GetProperty("notes").GetString(), PreviewPayoffStrategyRead.DefaultProvenance.Notes);

        var expectedSession = invariants.GetProperty("zeroSessionTokenIssuance");
        Assert.Equal(expectedSession.GetProperty("enforced").GetBoolean(), PreviewPayoffStrategyRead.DefaultSessionSecurity.Enforced);
        Assert.Null(PreviewPayoffStrategyRead.DefaultSessionSecurity.Session);
        Assert.Null(PreviewPayoffStrategyRead.DefaultSessionSecurity.Token);
        Assert.False(PreviewPayoffStrategyRead.DefaultSessionSecurity.AllowBearerTokens);
        Assert.False(PreviewPayoffStrategyRead.DefaultSessionSecurity.AllowSessionCookies);
        Assert.False(PreviewPayoffStrategyRead.DefaultSessionSecurity.AllowJwtTokens);

        var expectedMutation = invariants.GetProperty("zeroMutationTokens");
        Assert.Equal(expectedMutation.GetProperty("enforced").GetBoolean(), PreviewPayoffStrategyRead.DefaultMutationSecurity.Enforced);
        Assert.False(PreviewPayoffStrategyRead.DefaultMutationSecurity.MutationsAllowed);
        Assert.False(PreviewPayoffStrategyRead.DefaultMutationSecurity.SubscriptionsAllowed);
        Assert.False(PreviewPayoffStrategyRead.DefaultMutationSecurity.AllowWriteTokens);
        Assert.False(PreviewPayoffStrategyRead.DefaultMutationSecurity.CsrfSessionElevation);

        Assert.True(invariants.GetProperty("noHumanGateWaiver").GetBoolean());
        var expectedGates = invariants.GetProperty("preservedDeliveryGates").EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], expectedGates);
        Assert.Equal(PreviewPayoffStrategyConstants.PreservedDeliveryGates.ToArray(), expectedGates);

        var (client, _, _) = CreateLoopbackClient("Production");
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            "{ previewPaymentSchedule(limit: 1) { isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus boundaryNotice recommendationNotice } previewPayoffStrategies { isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus boundaryNotice recommendationNotice } previewInterestSavings { isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus boundaryNotice recommendationNotice } }");

        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            AssertNoCorsOrCookieHeaders(response);
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var data = doc.RootElement.GetProperty("data");
            foreach (var field in new[] { "previewPaymentSchedule", "previewPayoffStrategies", "previewInterestSavings" })
            {
                var obj = data.GetProperty(field);
                Assert.True(obj.GetProperty("isSynthetic").GetBoolean());
                Assert.False(obj.GetProperty("isVerifiedSource").GetBoolean());
                Assert.True(obj.GetProperty("isReadOnlyPreview").GetBoolean());
                Assert.Equal("synthetic_preview", obj.GetProperty("provenanceStatus").GetString());
                Assert.Equal(PreviewPayoffStrategyConstants.BoundaryNotice, obj.GetProperty("boundaryNotice").GetString());
                Assert.Equal(PreviewPayoffStrategyConstants.RecommendationNotice, obj.GetProperty("recommendationNotice").GetString());
            }
        }
    }

    [Fact]
    public async Task Regression_AllFourteenEndpoints_DF_BE_001_Through_040_ExecuteTogetherAndConcurrently()
    {
        var (client, _, _) = CreateLoopbackClient();

        async Task AssertCompoundSuccessAsync()
        {
            var (response, rawBody, doc) = await PostGraphQLAsync(
                client,
                AllFourteenEndpointsCompoundQuery,
                new
                {
                    knownSourceId = "fixture-housing-loan",
                    draftLabel = "Compound 14-Endpoint Regression Draft",
                    draftPaise = "2000000",
                    draftDate = "2026-12-25",
                    consentCategory = "analytics",
                    locale = "hi-IN",
                    strategy = "avalanche",
                    extraMonthlyPaymentPaise = "500000",
                    referenceDate = "2026-11-18"
                });

            using (response)
            using (doc)
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                AssertNoCorsOrCookieHeaders(response);
                AssertZeroCredentialAndBankBrandExposure(rawBody);
                Assert.False(doc.RootElement.TryGetProperty("errors", out _), $"Unexpected GraphQL errors: {rawBody}");

                var data = doc.RootElement.GetProperty("data");

                // 1. overview (DF-BE-001..016)
                var overview = data.GetProperty("overview");
                Assert.Equal("INR", overview.GetProperty("currency").GetString());
                Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
                Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
                Assert.Equal("unavailable", overview.GetProperty("source").GetString());

                // 2. previewSources (DF-BE-019)
                var sources = data.GetProperty("previewSources");
                Assert.Equal(6, sources.GetProperty("totalCount").GetInt32());
                Assert.True(sources.GetProperty("isSynthetic").GetBoolean());
                Assert.True(sources.GetProperty("isReadOnlyPreview").GetBoolean());

                // 3. previewSourceById (DF-BE-019)
                var known = data.GetProperty("knownSource");
                Assert.True(known.GetProperty("isSynthetic").GetBoolean());
                Assert.Equal("fixture-housing-loan", known.GetProperty("item").GetProperty("id").GetString());
                Assert.False(known.GetProperty("provenance").GetProperty("isVerifiedSource").GetBoolean());

                // 4. previewUpcomingDue (DF-BE-020)
                var upcoming = data.GetProperty("previewUpcomingDue");
                Assert.True(upcoming.GetProperty("isPreviewMode").GetBoolean());
                Assert.True(upcoming.GetProperty("isSynthetic").GetBoolean());
                Assert.Equal(3, upcoming.GetProperty("totalCount").GetInt32());

                // 5. previewActivity (DF-BE-021)
                var activity = data.GetProperty("previewActivity");
                Assert.True(activity.GetProperty("isSynthetic").GetBoolean());
                Assert.Equal(4, activity.GetProperty("totalCount").GetInt32());

                // 6. validateDebtEntryDraftPreview (DF-BE-024)
                var draft = data.GetProperty("validateDebtEntryDraftPreview");
                Assert.True(draft.GetProperty("isValid").GetBoolean());
                Assert.Equal("2000000", draft.GetProperty("amountPaise").GetString());
                Assert.True(draft.GetProperty("isSynthetic").GetBoolean());
                Assert.True(draft.GetProperty("isNonTransactional").GetBoolean());

                // 7. previewPayoffSummary (DF-BE-025)
                var summary = data.GetProperty("previewPayoffSummary");
                Assert.Equal("47000000", summary.GetProperty("totalOutstandingPaise").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("projectionStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("strategyRecommendation").GetString());
                Assert.True(summary.GetProperty("isSynthetic").GetBoolean());

                // 8. previewAccountCapabilities (DF-BE-029)
                var capabilities = data.GetProperty("previewAccountCapabilities");
                Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetString());
                Assert.False(capabilities.GetProperty("canSignIn").GetBoolean());
                Assert.False(capabilities.GetProperty("authFlowAvailable").GetBoolean());
                Assert.Contains("G0-G5", capabilities.GetProperty("boundaryNotices").GetProperty("helpWiringNotice").GetString()!, StringComparison.Ordinal);

                // 9. previewConsentDisclosures (DF-BE-030)
                var disclosures = data.GetProperty("previewConsentDisclosures");
                var category = Assert.Single(disclosures.GetProperty("categories").EnumerateArray());
                Assert.Equal("analytics", category.GetProperty("category").GetString());
                Assert.False(category.GetProperty("defaultState").GetBoolean());

                // 10. previewSupportedLocales (DF-BE-034)
                var locales = data.GetProperty("previewSupportedLocales");
                Assert.Equal(["en-IN", "hi-IN", "mr-IN"], locales.GetProperty("supportedLocales").EnumerateArray().Select(e => e.GetString()!).ToArray());
                Assert.Equal("en-IN", locales.GetProperty("defaultLocale").GetString());

                // 11. previewSignedOutBoundary (DF-BE-035)
                var signedOutBoundary = data.GetProperty("previewSignedOutBoundary");
                Assert.True(signedOutBoundary.GetProperty("guestModeActive").GetBoolean());
                Assert.True(signedOutBoundary.GetProperty("zeroPersistence").GetBoolean());
                Assert.Contains("G0-G5", signedOutBoundary.GetProperty("boundaryNotices").GetProperty("helpWiringNotice").GetString()!, StringComparison.Ordinal);

                // 12. previewPaymentSchedule (DF-BE-039)
                var schedule = data.GetProperty("previewPaymentSchedule");
                AssertScheduleMathematicalInvariants(schedule);
                Assert.Equal("avalanche", schedule.GetProperty("strategy").GetString());
                Assert.Equal(11, schedule.GetProperty("totalCount").GetInt32());
                Assert.Equal("1439739", schedule.GetProperty("totalInterestPaise").GetString());
                Assert.Equal("2027-10-05", schedule.GetProperty("debtFreeDate").GetString());

                // 13. previewPayoffStrategies (DF-BE-040)
                var strategies = data.GetProperty("previewPayoffStrategies");
                Assert.Equal("500000", strategies.GetProperty("extraMonthlyPaymentPaise").GetString());
                Assert.Equal(11, strategies.GetProperty("avalanche").GetProperty("payoffMonths").GetInt32());
                Assert.Equal("1439739", strategies.GetProperty("avalanche").GetProperty("totalInterestPaise").GetString());

                // 14. previewInterestSavings (DF-BE-040)
                var savings = data.GetProperty("previewInterestSavings");
                Assert.Equal("avalanche", savings.GetProperty("strategy").GetString());
                Assert.Equal("1523954", savings.GetProperty("totalInterestSavedPaise").GetString());
                Assert.Equal(6, savings.GetProperty("monthsSaved").GetInt32());
            }
        }

        await AssertCompoundSuccessAsync();
        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => AssertCompoundSuccessAsync()));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
