namespace DebtFree.Api.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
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
/// Loopback HTTP GraphQL contract parity against DF-BE-042 (PREVIEW_FINANCIAL_HEALTH_CONTRACT.json),
/// DTI band and emergency buffer math/zero-vs-missing invariants, schema/security boundaries,
/// synthetic provenance, G0-G5 delivery gate preservation, and full 16-endpoint regression tests
/// (DF-BE-001..045) for DF-BE-046.
/// </summary>
public class PreviewFinancialHealthParityTests : IClassFixture<PreviewFinancialHealthParityTests.LoopbackServerFixture>, IDisposable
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

    public PreviewFinancialHealthParityTests(LoopbackServerFixture fixture)
    {
        _fixture = fixture;
    }

    private const string Sentinel = "PRIVATE_FINANCIAL_HEALTH_PARITY_SENTINEL";
    private static readonly Regex InputPaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);
    private static readonly Regex ComputedPaiseRegex = new("^(0|[1-9][0-9]{0,19})$", RegexOptions.Compiled);

    private const string DtiReadinessQuery = """
        query ParityPreviewDtiReadiness(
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

    private const string EmergencyBufferQuery = """
        query ParityPreviewEmergencyBuffer(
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

    private const string AllSixteenEndpointsCompoundQuery = """
        query AllSixteenEndpointsRegression(
          $knownSourceId: String!,
          $draftLabel: String,
          $draftPaise: String,
          $draftDate: String,
          $consentCategory: String,
          $locale: String,
          $strategy: String,
          $extraMonthlyPaymentPaise: String,
          $referenceDate: String,
          $dtiScenario: String,
          $bufferScenario: String,
          $targetMonths: Int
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
          previewDtiReadiness(scenario: $dtiScenario) {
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
          previewEmergencyBuffer(scenario: $bufferScenario, targetMonths: $targetMonths) {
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

    private const string IntrospectionSchemaQuery = """
        query IntrospectFinancialHealthSchema {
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
        var candidate = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_FINANCIAL_HEALTH_CONTRACT.json");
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

    private static void AssertPaiseJsonString(JsonElement element, string fieldName, Regex regex)
    {
        Assert.Equal(JsonValueKind.String, element.ValueKind);
        var text = element.GetString()!;
        Assert.True(regex.IsMatch(text), $"Field '{fieldName}' must be non-negative integer paise string, got '{text}'.");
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
        Assert.Equal(PreviewFinancialHealthConstants.PreservedDeliveryGates.ToArray(), pendingGates);

        var (_, uri, _) = CreateLoopbackClient();
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("127.0.0.1", uri.Host);
    }

    [Fact]
    public async Task ContractParity_LiveSchemaAndHttpIntrospection_MatchDFBE042ContractDefinition()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contract = contractDoc.RootElement;

        var expectedSchemaTypes = ParseContractSchemaTypes(contract.GetProperty("graphqlSchemaDefinition"));
        Assert.Equal(
            ["PreviewDtiReadinessResult", "PreviewEmergencyBufferResult"],
            expectedSchemaTypes.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        var (client, _, factory) = CreateLoopbackClient();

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

        foreach (var queryName in new[] { "previewDtiReadiness", "previewEmergencyBuffer" })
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

            var introspectedQueryFields = introspectionObjects["Query"].GetProperty("fields").EnumerateArray()
                .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
            foreach (var queryName in new[] { "previewDtiReadiness", "previewEmergencyBuffer" })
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
    public async Task Loopback_DFBE042ContractQueryExamples_MatchLiveHttpResponsesExactJson()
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

    [Fact]
    public async Task Loopback_DtiReadinessAndEmergencyBuffer_ScenarioSeedsThresholdsAndZeroVsMissingConsistency()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var queries = contractDoc.RootElement.GetProperty("queries");

        var dtiSpec = queries.GetProperty("previewDtiReadiness");
        var contractDtiScenarios = dtiSpec.GetProperty("arguments").GetProperty("scenario")
            .GetProperty("allowedValues").EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(PreviewFinancialHealthConstants.AllowedDtiScenarios.ToArray(), contractDtiScenarios);

        var bufferSpec = queries.GetProperty("previewEmergencyBuffer");
        var contractBufferScenarios = bufferSpec.GetProperty("arguments").GetProperty("scenario")
            .GetProperty("allowedValues").EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(PreviewFinancialHealthConstants.AllowedBufferScenarios.ToArray(), contractBufferScenarios);

        var (client, _, _) = CreateLoopbackClient();

        // 1. All DTI contract scenario seeds match live HTTP execution & zero-vs-missing invariants
        var dtiSeeds = dtiSpec.GetProperty("scenarioSeeds");
        foreach (var scenario in contractDtiScenarios)
        {
            var seed = dtiSeeds.GetProperty(scenario);
            var expectedIncome = seed.GetProperty("monthlyIncomePaise").ValueKind == JsonValueKind.Null
                ? null
                : seed.GetProperty("monthlyIncomePaise").GetString();
            var expectedObligations = seed.GetProperty("monthlyObligationsPaise").ValueKind == JsonValueKind.Null
                ? null
                : seed.GetProperty("monthlyObligationsPaise").GetString();

            var (resp, body, doc) = await PostGraphQLAsync(client, DtiReadinessQuery, new { scenario });
            using (resp)
            using (doc)
            {
                Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                AssertNoCorsOrCookieHeaders(resp);
                AssertZeroCredentialAndBankBrandExposure(body);
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));

                var dti = doc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
                Assert.Equal(scenario, dti.GetProperty("scenario").GetString());
                Assert.Equal("INR", dti.GetProperty("currency").GetString());
                Assert.True(dti.GetProperty("isSynthetic").GetBoolean());
                Assert.False(dti.GetProperty("isVerifiedSource").GetBoolean());
                Assert.True(dti.GetProperty("isReadOnlyPreview").GetBoolean());

                if (expectedIncome is null)
                {
                    Assert.Equal(JsonValueKind.Null, dti.GetProperty("monthlyIncomePaise").ValueKind);
                }
                else
                {
                    AssertPaiseJsonString(dti.GetProperty("monthlyIncomePaise"), "monthlyIncomePaise", InputPaiseRegex);
                    Assert.Equal(expectedIncome, dti.GetProperty("monthlyIncomePaise").GetString());
                }

                if (expectedObligations is null)
                {
                    Assert.Equal(JsonValueKind.Null, dti.GetProperty("monthlyObligationsPaise").ValueKind);
                }
                else
                {
                    AssertPaiseJsonString(dti.GetProperty("monthlyObligationsPaise"), "monthlyObligationsPaise", InputPaiseRegex);
                    Assert.Equal(expectedObligations, dti.GetProperty("monthlyObligationsPaise").GetString());
                }

                if (scenario is "missing_inputs" or "zero_income")
                {
                    Assert.Equal(JsonValueKind.Null, dti.GetProperty("dtiBasisPoints").ValueKind);
                    Assert.Equal("unavailable", dti.GetProperty("band").GetString());
                    Assert.Equal("Unavailable", dti.GetProperty("bandLabel").GetString());
                    Assert.False(dti.GetProperty("isAvailable").GetBoolean());
                    Assert.Equal(scenario, dti.GetProperty("unavailableReason").GetString());
                    Assert.Equal("unavailable", dti.GetProperty("provenanceStatus").GetString());
                }
                else
                {
                    Assert.True(dti.GetProperty("isAvailable").GetBoolean());
                    Assert.Equal(JsonValueKind.Null, dti.GetProperty("unavailableReason").ValueKind);
                    Assert.Equal("synthetic_preview", dti.GetProperty("provenanceStatus").GetString());
                    Assert.Equal(JsonValueKind.Number, dti.GetProperty("dtiBasisPoints").ValueKind);
                }
            }
        }

        // 2. DTI threshold boundaries (3599, 3600, 4300, 4301 bps) and 18-digit extreme ratio clamp
        var dtiBoundaryCases = new (string Income, string Obligations, int ExpectedBps, string ExpectedBand)[]
        {
            ("10000000", "3599000", 3599, "healthy"),
            ("10000000", "3600000", 3600, "moderate"),
            ("10000000", "4300000", 4300, "moderate"),
            ("10000000", "4301000", 4301, "strained"),
            ("10000000", "0", 0, "healthy"),
            ("1", "999999999999999999", 1_000_000, "strained")
        };

        foreach (var (income, obligations, expectedBps, expectedBand) in dtiBoundaryCases)
        {
            var (resp, body, doc) = await PostGraphQLAsync(client, DtiReadinessQuery, new
            {
                scenario = "sample_moderate",
                monthlyIncomePaise = income,
                monthlyObligationsPaise = obligations
            });
            using (resp)
            using (doc)
            {
                Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                AssertZeroCredentialAndBankBrandExposure(body);
                var dti = doc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
                Assert.Equal(expectedBps, dti.GetProperty("dtiBasisPoints").GetInt32());
                Assert.Equal(expectedBand, dti.GetProperty("band").GetString());
                Assert.True(dti.GetProperty("isAvailable").GetBoolean());
            }
        }

        // 3. Partial missing-input DTI override keeps unavailable and never coerces to 0
        var (partialDtiResp, _, partialDtiDoc) = await PostGraphQLAsync(client, DtiReadinessQuery, new
        {
            scenario = "missing_inputs",
            monthlyIncomePaise = "10000000"
        });
        using (partialDtiResp)
        using (partialDtiDoc)
        {
            var dti = partialDtiDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
            Assert.Equal("10000000", dti.GetProperty("monthlyIncomePaise").GetString());
            Assert.Equal(JsonValueKind.Null, dti.GetProperty("monthlyObligationsPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, dti.GetProperty("dtiBasisPoints").ValueKind);
            Assert.Equal("unavailable", dti.GetProperty("band").GetString());
            Assert.False(dti.GetProperty("isAvailable").GetBoolean());
            Assert.Equal("missing_inputs", dti.GetProperty("unavailableReason").GetString());
            Assert.Equal("unavailable", dti.GetProperty("provenanceStatus").GetString());
        }

        // 4. All emergency buffer scenario seeds match live HTTP execution & zero-vs-missing invariants
        var bufferSeeds = bufferSpec.GetProperty("scenarioSeeds");
        foreach (var scenario in contractBufferScenarios)
        {
            var seed = bufferSeeds.GetProperty(scenario);
            var expectedReserve = seed.GetProperty("liquidReservePaise").ValueKind == JsonValueKind.Null
                ? null
                : seed.GetProperty("liquidReservePaise").GetString();
            var expectedEssentials = seed.GetProperty("monthlyEssentialPaise").ValueKind == JsonValueKind.Null
                ? null
                : seed.GetProperty("monthlyEssentialPaise").GetString();

            var (resp, body, doc) = await PostGraphQLAsync(client, EmergencyBufferQuery, new { scenario });
            using (resp)
            using (doc)
            {
                Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
                AssertNoCorsOrCookieHeaders(resp);
                AssertZeroCredentialAndBankBrandExposure(body);
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));

                var buf = doc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
                Assert.Equal(scenario, buf.GetProperty("scenario").GetString());
                Assert.Equal(3, buf.GetProperty("targetMonths").GetInt32());
                Assert.True(buf.GetProperty("isSynthetic").GetBoolean());
                Assert.False(buf.GetProperty("isVerifiedSource").GetBoolean());
                Assert.True(buf.GetProperty("isReadOnlyPreview").GetBoolean());

                if (expectedReserve is null)
                {
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("liquidReservePaise").ValueKind);
                }
                else
                {
                    AssertPaiseJsonString(buf.GetProperty("liquidReservePaise"), "liquidReservePaise", InputPaiseRegex);
                    Assert.Equal(expectedReserve, buf.GetProperty("liquidReservePaise").GetString());
                }

                if (expectedEssentials is null)
                {
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("monthlyEssentialPaise").ValueKind);
                }
                else
                {
                    AssertPaiseJsonString(buf.GetProperty("monthlyEssentialPaise"), "monthlyEssentialPaise", InputPaiseRegex);
                    Assert.Equal(expectedEssentials, buf.GetProperty("monthlyEssentialPaise").GetString());
                }

                if (scenario is "missing_inputs" or "zero_essentials")
                {
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("targetBufferPaise").ValueKind);
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("shortfallOrSurplusPaise").ValueKind);
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("shortfallPaise").ValueKind);
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("surplusPaise").ValueKind);
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("coverageMonthsTenths").ValueKind);
                    Assert.Equal("unavailable", buf.GetProperty("bufferStatus").GetString());
                    Assert.False(buf.GetProperty("isAvailable").GetBoolean());
                    Assert.Equal("unavailable", buf.GetProperty("provenanceStatus").GetString());
                    var expectedReason = scenario == "zero_essentials" ? "zero_essential_expenses" : "missing_inputs";
                    Assert.Equal(expectedReason, buf.GetProperty("unavailableReason").GetString());
                }
                else
                {
                    Assert.True(buf.GetProperty("isAvailable").GetBoolean());
                    Assert.Equal(JsonValueKind.Null, buf.GetProperty("unavailableReason").ValueKind);
                    Assert.Equal("synthetic_preview", buf.GetProperty("provenanceStatus").GetString());
                    AssertPaiseJsonString(buf.GetProperty("targetBufferPaise"), "targetBufferPaise", ComputedPaiseRegex);
                    AssertPaiseJsonString(buf.GetProperty("shortfallOrSurplusPaise"), "shortfallOrSurplusPaise", ComputedPaiseRegex);
                    AssertPaiseJsonString(buf.GetProperty("shortfallPaise"), "shortfallPaise", ComputedPaiseRegex);
                    AssertPaiseJsonString(buf.GetProperty("surplusPaise"), "surplusPaise", ComputedPaiseRegex);
                    Assert.Equal(JsonValueKind.Number, buf.GetProperty("coverageMonthsTenths").ValueKind);
                }
            }
        }

        // 5. 18-digit paise * 12 months => 20-digit computed output string without overflow or float rounding
        var (bigResp, _, bigDoc) = await PostGraphQLAsync(client, EmergencyBufferQuery, new
        {
            scenario = "sample_shortfall",
            liquidReservePaise = "0",
            monthlyEssentialPaise = "999999999999999999",
            targetMonths = 12
        });
        using (bigResp)
        using (bigDoc)
        {
            var buf = bigDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
            Assert.Equal("11999999999999999988", buf.GetProperty("targetBufferPaise").GetString());
            Assert.Equal("11999999999999999988", buf.GetProperty("shortfallOrSurplusPaise").GetString());
            Assert.Equal("11999999999999999988", buf.GetProperty("shortfallPaise").GetString());
            Assert.Equal("0", buf.GetProperty("surplusPaise").GetString());
            Assert.Equal(0, buf.GetProperty("coverageMonthsTenths").GetInt32());
            Assert.Equal("shortfall", buf.GetProperty("bufferStatus").GetString());
            AssertPaiseJsonString(buf.GetProperty("targetBufferPaise"), "targetBufferPaise", ComputedPaiseRegex);
        }
    }

    [Fact]
    public async Task ContractParity_ValidationErrorCodes_MatchDFBE042ContractWithoutEchoingHostileInputs()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contractErrors = contractDoc.RootElement.GetProperty("validationErrorCodes").EnumerateArray()
            .ToDictionary(
                e => e.GetProperty("code").GetString()!,
                e => (Field: e.GetProperty("field").GetString()!, Message: e.GetProperty("message").GetString()!),
                StringComparer.Ordinal);

        Assert.Equal(
            ["INVALID_PAISE_AMOUNT", "INVALID_SCENARIO", "INVALID_TARGET_MONTHS"],
            contractErrors.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        var (client, _, _) = CreateLoopbackClient();

        var cases = new (string Query, object Variables, string ExpectedCode, string ExpectedField, string HostileInput)[]
        {
            (DtiReadinessQuery, new { scenario = "jwt_token" }, "INVALID_SCENARIO", "scenario", "jwt_token"),
            (DtiReadinessQuery, new { scenario = "hdfc" }, "INVALID_SCENARIO", "scenario", "hdfc"),
            (DtiReadinessQuery, new { monthlyIncomePaise = "-1" }, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise", "-1"),
            (DtiReadinessQuery, new { monthlyIncomePaise = "0100" }, "INVALID_PAISE_AMOUNT", "monthlyIncomePaise", "0100"),
            (DtiReadinessQuery, new { monthlyObligationsPaise = "12.50" }, "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise", "12.50"),
            (DtiReadinessQuery, new { monthlyObligationsPaise = "1000000000000000000" }, "INVALID_PAISE_AMOUNT", "monthlyObligationsPaise", "1000000000000000000"),
            (EmergencyBufferQuery, new { scenario = "access_token" }, "INVALID_SCENARIO", "scenario", "access_token"),
            (EmergencyBufferQuery, new { scenario = "icici" }, "INVALID_SCENARIO", "scenario", "icici"),
            (EmergencyBufferQuery, new { liquidReservePaise = "-500" }, "INVALID_PAISE_AMOUNT", "liquidReservePaise", "-500"),
            (EmergencyBufferQuery, new { liquidReservePaise = "00" }, "INVALID_PAISE_AMOUNT", "liquidReservePaise", "00"),
            (EmergencyBufferQuery, new { monthlyEssentialPaise = "99.99" }, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise", "99.99"),
            (EmergencyBufferQuery, new { monthlyEssentialPaise = "1000000000000000000" }, "INVALID_PAISE_AMOUNT", "monthlyEssentialPaise", "1000000000000000000"),
            (EmergencyBufferQuery, new { targetMonths = 0 }, "INVALID_TARGET_MONTHS", "targetMonths", "0"),
            (EmergencyBufferQuery, new { targetMonths = -3 }, "INVALID_TARGET_MONTHS", "targetMonths", "-3"),
            (EmergencyBufferQuery, new { targetMonths = 13 }, "INVALID_TARGET_MONTHS", "targetMonths", "13")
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
                Assert.Equal(testCase.ExpectedField, extensions.GetProperty("field").GetString());
                Assert.Contains(testCase.ExpectedField, expected.Field, StringComparison.Ordinal);

                var message = error.GetProperty("message").GetString()!;
                if (testCase.ExpectedCode == "INVALID_PAISE_AMOUNT")
                {
                    // Runtime reuses shared PreviewQueryValidation.ValidatePaise message.
                    Assert.Equal("Monetary value must be a non-negative integer paise string up to 18 digits without leading zeros.", message);
                }
                else
                {
                    Assert.Equal(expected.Message, message);
                }
                Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(message));
                if (testCase.HostileInput.Length > 2)
                {
                    Assert.DoesNotContain(testCase.HostileInput, message, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Theory]
    [InlineData("mutation { saveDtiReadiness(scenario: \"sample_healthy\") { band } }")]
    [InlineData("mutation { saveEmergencyBuffer(scenario: \"sample_surplus\", targetMonths: 6) { bufferStatus } }")]
    [InlineData("mutation { persistFinancialHealth(dtiBasisPoints: 2500) { currency } }")]
    [InlineData("mutation { previewDtiReadiness { currency } }")]
    [InlineData("mutation { previewEmergencyBuffer { currency } }")]
    [InlineData("subscription { previewDtiReadiness { currency } }")]
    [InlineData("subscription { previewEmergencyBuffer { currency } }")]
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
            """
            query ForgedAuthFinancialHealth {
              previewDtiReadiness(scenario: "sample_moderate") {
                dtiBasisPoints
                band
                isSynthetic
                isVerifiedSource
                isReadOnlyPreview
                provenanceStatus
              }
              previewEmergencyBuffer(scenario: "sample_shortfall", targetMonths: 3) {
                targetBufferPaise
                bufferStatus
                isSynthetic
                isVerifiedSource
                isReadOnlyPreview
                provenanceStatus
              }
            }
            """,
            variables: null,
            request => AttachForgedAuthMetadata(request, origin));

        using (postResponse)
        using (postDoc)
        {
            Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
            AssertNoCorsOrCookieHeaders(postResponse);
            AssertZeroCredentialAndBankBrandExposure(postBody);
            Assert.False(postDoc.RootElement.TryGetProperty("errors", out _));

            var data = postDoc.RootElement.GetProperty("data");
            var dti = data.GetProperty("previewDtiReadiness");
            Assert.Equal(4000, dti.GetProperty("dtiBasisPoints").GetInt32());
            Assert.Equal("moderate", dti.GetProperty("band").GetString());
            Assert.True(dti.GetProperty("isSynthetic").GetBoolean());
            Assert.False(dti.GetProperty("isVerifiedSource").GetBoolean());
            Assert.True(dti.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal("synthetic_preview", dti.GetProperty("provenanceStatus").GetString());

            var buffer = data.GetProperty("previewEmergencyBuffer");
            Assert.Equal("9000000", buffer.GetProperty("targetBufferPaise").GetString());
            Assert.Equal("shortfall", buffer.GetProperty("bufferStatus").GetString());
            Assert.True(buffer.GetProperty("isSynthetic").GetBoolean());
            Assert.False(buffer.GetProperty("isVerifiedSource").GetBoolean());
            Assert.True(buffer.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal("synthetic_preview", buffer.GetProperty("provenanceStatus").GetString());
        }

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var getQuery = Uri.EscapeDataString(
            "{ previewDtiReadiness { dtiBasisPoints band isSynthetic isVerifiedSource } previewEmergencyBuffer { targetBufferPaise bufferStatus isSynthetic isVerifiedSource } }");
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
        Assert.Equal(4000, getData.GetProperty("previewDtiReadiness").GetProperty("dtiBasisPoints").GetInt32());
        Assert.False(getData.GetProperty("previewDtiReadiness").GetProperty("isVerifiedSource").GetBoolean());
        Assert.Equal("9000000", getData.GetProperty("previewEmergencyBuffer").GetProperty("targetBufferPaise").GetString());
        Assert.False(getData.GetProperty("previewEmergencyBuffer").GetProperty("isVerifiedSource").GetBoolean());

        using var optionsRequest = new HttpRequestMessage(HttpMethod.Options, "/graphql");
        optionsRequest.Headers.TryAddWithoutValidation("Origin", origin);
        optionsRequest.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
        optionsRequest.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization,content-type");

        using var optionsResponse = await client.SendAsync(optionsRequest, cts.Token);
        AssertNoCorsOrCookieHeaders(optionsResponse);
    }

    [Theory]
    [InlineData("{ previewDtiReadiness(token: \"Bearer forged\") { currency } }")]
    [InlineData("{ previewDtiReadiness(accessToken: \"forged\") { currency } }")]
    [InlineData("{ previewDtiReadiness(userId: \"forged\") { currency } }")]
    [InlineData("{ previewDtiReadiness(persist: true) { currency } }")]
    [InlineData("{ previewDtiReadiness { session token accessToken jwtToken refreshToken password secretKey } }")]
    [InlineData("{ previewEmergencyBuffer(token: \"Bearer forged\") { currency } }")]
    [InlineData("{ previewEmergencyBuffer(accessToken: \"forged\") { currency } }")]
    [InlineData("{ previewEmergencyBuffer(userId: \"forged\") { currency } }")]
    [InlineData("{ previewEmergencyBuffer(persist: true) { currency } }")]
    [InlineData("{ previewEmergencyBuffer { session token accessToken jwtToken refreshToken password secretKey } }")]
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

    [Theory]
    [InlineData(null)]
    [InlineData("Production")]
    public async Task Security_ServiceExceptionsAndOversizedPayload_RedactedUnder500(string? environmentName)
    {
        var dtiReader = new CountingThrowingPreviewDtiReadinessRead();
        var bufferReader = new CountingThrowingPreviewEmergencyBufferRead();
        var (throwingClient, _, _) = CreateLoopbackClient(environmentName, services =>
        {
            var dtiDesc = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewDtiReadinessRead));
            if (dtiDesc is not null) services.Remove(dtiDesc);
            services.AddSingleton<IPreviewDtiReadinessRead>(dtiReader);

            var bufDesc = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewEmergencyBufferRead));
            if (bufDesc is not null) services.Remove(bufDesc);
            services.AddSingleton<IPreviewEmergencyBufferRead>(bufferReader);
        });

        foreach (var q in new[]
        {
            "{ previewDtiReadiness { currency } }",
            "{ previewEmergencyBuffer { currency } }"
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

        Assert.Equal(1, dtiReader.Invocations);
        Assert.Equal(1, bufferReader.Invocations);

        var (healthyClient, _, _) = CreateLoopbackClient(environmentName);
        var hugePaise = new string('9', LocalOnlyHost.MaxRequestBodyBytes + 1024);
        var oversizedResponse = await healthyClient.PostAsJsonAsync(
            "/graphql",
            new { query = DtiReadinessQuery, variables = new { monthlyIncomePaise = hugePaise } });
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
        var allowedProvenanceStatuses = expectedProvenance.GetProperty("allowedProvenanceStatuses")
            .EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(["synthetic_preview", "unavailable"], allowedProvenanceStatuses);
        Assert.Equal(PreviewFinancialHealthConstants.VerificationStatus, expectedProvenance.GetProperty("verificationStatus").GetString());
        Assert.Equal(expectedProvenance.GetProperty("isSynthetic").GetBoolean(), PreviewFinancialHealthRead.DefaultProvenance.IsSynthetic);
        Assert.Equal(expectedProvenance.GetProperty("isVerifiedSource").GetBoolean(), PreviewFinancialHealthRead.DefaultProvenance.IsVerifiedSource);
        Assert.Contains(PreviewFinancialHealthRead.DefaultProvenance.ProvenanceStatus, allowedProvenanceStatuses);
        Assert.Equal(expectedProvenance.GetProperty("isReadOnlyPreview").GetBoolean(), PreviewFinancialHealthRead.DefaultProvenance.IsReadOnlyPreview);
        Assert.Equal(expectedProvenance.GetProperty("notes").GetString(), PreviewFinancialHealthRead.DefaultProvenance.Notes);

        var expectedSession = invariants.GetProperty("zeroSessionTokenIssuance");
        Assert.Equal(expectedSession.GetProperty("enforced").GetBoolean(), PreviewFinancialHealthRead.DefaultSessionSecurity.Enforced);
        Assert.Null(PreviewFinancialHealthRead.DefaultSessionSecurity.Session);
        Assert.Null(PreviewFinancialHealthRead.DefaultSessionSecurity.Token);
        Assert.False(PreviewFinancialHealthRead.DefaultSessionSecurity.AllowBearerTokens);
        Assert.False(PreviewFinancialHealthRead.DefaultSessionSecurity.AllowSessionCookies);
        Assert.False(PreviewFinancialHealthRead.DefaultSessionSecurity.AllowJwtTokens);
        Assert.Equal(expectedSession.GetProperty("notes").GetString(), PreviewFinancialHealthRead.DefaultSessionSecurity.Notes);

        var expectedMutation = invariants.GetProperty("zeroMutationTokens");
        Assert.Equal(expectedMutation.GetProperty("enforced").GetBoolean(), PreviewFinancialHealthRead.DefaultMutationSecurity.Enforced);
        Assert.False(PreviewFinancialHealthRead.DefaultMutationSecurity.MutationsAllowed);
        Assert.False(PreviewFinancialHealthRead.DefaultMutationSecurity.SubscriptionsAllowed);
        Assert.False(PreviewFinancialHealthRead.DefaultMutationSecurity.AllowWriteTokens);
        Assert.False(PreviewFinancialHealthRead.DefaultMutationSecurity.CsrfSessionElevation);
        Assert.Equal(expectedMutation.GetProperty("notes").GetString(), PreviewFinancialHealthRead.DefaultMutationSecurity.Notes);

        Assert.True(invariants.GetProperty("noHumanGateWaiver").GetBoolean());
        var expectedGates = invariants.GetProperty("preservedDeliveryGates").EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], expectedGates);
        Assert.Equal(PreviewFinancialHealthConstants.PreservedDeliveryGates.ToArray(), expectedGates);

        var (client, _, _) = CreateLoopbackClient("Production");
        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            """
            {
              previewDtiReadiness {
                isSynthetic
                isVerifiedSource
                isReadOnlyPreview
                provenanceStatus
                boundaryNotice
                recommendationNotice
              }
              previewEmergencyBuffer {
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
            AssertNoCorsOrCookieHeaders(response);
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var data = doc.RootElement.GetProperty("data");
            var dti = data.GetProperty("previewDtiReadiness");
            Assert.True(dti.GetProperty("isSynthetic").GetBoolean());
            Assert.False(dti.GetProperty("isVerifiedSource").GetBoolean());
            Assert.True(dti.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal("synthetic_preview", dti.GetProperty("provenanceStatus").GetString());
            Assert.Equal(PreviewFinancialHealthConstants.BoundaryNotice, dti.GetProperty("boundaryNotice").GetString());
            Assert.Equal(PreviewFinancialHealthConstants.DtiRecommendationNotice, dti.GetProperty("recommendationNotice").GetString());

            var buffer = data.GetProperty("previewEmergencyBuffer");
            Assert.True(buffer.GetProperty("isSynthetic").GetBoolean());
            Assert.False(buffer.GetProperty("isVerifiedSource").GetBoolean());
            Assert.True(buffer.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal("synthetic_preview", buffer.GetProperty("provenanceStatus").GetString());
            Assert.Equal(PreviewFinancialHealthConstants.BoundaryNotice, buffer.GetProperty("boundaryNotice").GetString());
            Assert.Equal(PreviewFinancialHealthConstants.BufferRecommendationNotice, buffer.GetProperty("recommendationNotice").GetString());
        }
    }

    [Fact]
    public async Task Regression_AllSixteenEndpoints_DF_BE_001_Through_045_ExecuteTogetherAndConcurrently()
    {
        var (client, _, _) = CreateLoopbackClient();

        async Task AssertCompoundSuccessAsync()
        {
            var (response, rawBody, doc) = await PostGraphQLAsync(
                client,
                AllSixteenEndpointsCompoundQuery,
                new
                {
                    knownSourceId = "fixture-housing-loan",
                    draftLabel = "Compound 16-Endpoint Regression Draft",
                    draftPaise = "2000000",
                    draftDate = "2026-12-25",
                    consentCategory = "analytics",
                    locale = "hi-IN",
                    strategy = "avalanche",
                    extraMonthlyPaymentPaise = "500000",
                    referenceDate = "2026-11-18",
                    dtiScenario = "sample_healthy",
                    bufferScenario = "sample_surplus",
                    targetMonths = 3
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

                // 15. previewDtiReadiness (DF-BE-044)
                var dti = data.GetProperty("previewDtiReadiness");
                Assert.Equal("sample_healthy", dti.GetProperty("scenario").GetString());
                Assert.Equal(2500, dti.GetProperty("dtiBasisPoints").GetInt32());
                Assert.Equal("healthy", dti.GetProperty("band").GetString());
                Assert.True(dti.GetProperty("isAvailable").GetBoolean());
                Assert.True(dti.GetProperty("isSynthetic").GetBoolean());
                Assert.False(dti.GetProperty("isVerifiedSource").GetBoolean());

                // 16. previewEmergencyBuffer (DF-BE-045)
                var buffer = data.GetProperty("previewEmergencyBuffer");
                Assert.Equal("sample_surplus", buffer.GetProperty("scenario").GetString());
                Assert.Equal(3, buffer.GetProperty("targetMonths").GetInt32());
                Assert.Equal("9000000", buffer.GetProperty("targetBufferPaise").GetString());
                Assert.Equal("6000000", buffer.GetProperty("surplusPaise").GetString());
                Assert.Equal("0", buffer.GetProperty("shortfallPaise").GetString());
                Assert.Equal(50, buffer.GetProperty("coverageMonthsTenths").GetInt32());
                Assert.Equal("surplus", buffer.GetProperty("bufferStatus").GetString());
                Assert.True(buffer.GetProperty("isAvailable").GetBoolean());
                Assert.True(buffer.GetProperty("isSynthetic").GetBoolean());
                Assert.False(buffer.GetProperty("isVerifiedSource").GetBoolean());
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
