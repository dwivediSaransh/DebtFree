using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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

public class PreviewAccountConsentParityTests : IDisposable
{
    private const string FullCapabilitiesAndConsentQuery = """
        query FullAccountAndConsentParity($category: String) {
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

    private const string AllNineEndpointsCompoundQuery = """
        query AllNineEndpointsRegression(
          $knownSourceId: String!,
          $draftLabel: String,
          $draftPaise: String,
          $draftDate: String,
          $consentCategory: String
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
          previewUpcomingDue(limit: 10, referenceDate: "2026-11-18", scenario: "sample_list") {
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
          previewPayoffSummary(scenario: "sample_aggregate", includeDrafts: true, referenceDate: "2026-11-18") {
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
        }
        """;

    private const string IntrospectionSchemaQuery = """
        query IntrospectAccountConsentBoundary {
          __schema {
            queryType { name }
            mutationType { name }
            subscriptionType { name }
            types {
              name
              kind
              fields {
                name
                args { name }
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
        "baselinePayoffMonths",
        "baselineDebtFreeDate",
        "acceleratedPayoffMonths",
        "acceleratedDebtFreeDate"
    };

    private readonly List<IDisposable> _disposables = new();

    private (HttpClient Client, Uri BaseAddress, WebApplicationFactory<Program> Factory) CreateLoopbackClient(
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
        var candidate = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_ACCOUNT_AND_CONSENT_CONTRACT.json");
        return File.Exists(candidate) ? candidate : throw new FileNotFoundException("Bundled preview contract missing.", candidate);
    }

    private static async Task<(HttpResponseMessage Response, string RawBody, JsonDocument Document)> PostGraphQLAsync(
        HttpClient client,
        string query,
        object? variables = null,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var payload = variables is null ? (object)new { query } : new { query, variables };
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

        string[] extraCredentialTokens =
        [
            "refresh_token",
            "id_token",
            "client_secret",
            "Bearer ",
            "forged-jwt-token",
            "forged-session-token",
            "forged-access-token",
            "forged-user-id",
            "forged-account"
        ];
        foreach (var token in extraCredentialTokens)
        {
            Assert.DoesNotContain(token, rawBody, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var brand in PreviewContractConstants.ForbiddenBankBrands)
        {
            Assert.DoesNotContain(brand, rawBody, StringComparison.OrdinalIgnoreCase);
        }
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

    private static Dictionary<string, Dictionary<string, string>> ParseContractSchemaTypes(JsonElement contract)
    {
        var parsed = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var typeDefElement in contract.GetProperty("graphqlSchemaDefinition").GetProperty("types").EnumerateArray())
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
        Assert.Equal(PreviewAccountConsentConstants.PreservedDeliveryGates.ToArray(), pendingGates);

        var (_, uri, _) = CreateLoopbackClient();
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("127.0.0.1", uri.Host);
    }

    [Fact]
    public async Task ContractParity_LiveSchemaAndHttpIntrospection_MatchContractDefinition()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contract = contractDoc.RootElement;
        var expectedSchemaTypes = ParseContractSchemaTypes(contract);

        var (client, _, factory) = CreateLoopbackClient();

        // 1. Hot Chocolate Schema check
        var executor = await factory.Services.GetRequiredService<IRequestExecutorResolver>().GetRequestExecutorAsync();
        var schema = executor.Schema;
        Assert.Null(schema.MutationType);
        Assert.Null(schema.SubscriptionType);

        var liveObjectTypes = schema.Types
            .OfType<IObjectType>()
            .Where(t => !t.Name.StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(t => t.Name, StringComparer.Ordinal);

        // 2. Live HTTP Introspection check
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

                foreach (var (fieldName, expectedType) in expectedFields)
                {
                    Assert.Equal(expectedType, liveFields[fieldName]);
                    Assert.Equal(expectedType, introspectedFields[fieldName]);
                }

                // PreviewAccountCapabilities additionally exposes optional sessionExpiryNotices defined in contract.sessionExpiryNotices.
                if (typeName == "PreviewAccountCapabilities")
                {
                    Assert.Equal("AccountSessionExpiryNotices", liveFields["sessionExpiryNotices"]);
                    Assert.Equal("AccountSessionExpiryNotices", introspectedFields["sessionExpiryNotices"]);
                }
                else
                {
                    Assert.Equal(
                        expectedFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                        liveFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
                }
            }

            // Enforce forbidden surface tokens on all non-whitelisted schema elements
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
    public async Task Loopback_ContractQueryExamples_AndFullResponses_MatchContractJson()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contract = contractDoc.RootElement;

        var (client, _, _) = CreateLoopbackClient();

        // 1. Execute every example query in PREVIEW_ACCOUNT_AND_CONSENT_CONTRACT.json over live loopback HTTP
        foreach (var example in contract.GetProperty("queryExamples").EnumerateArray())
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

        // 2. Execute full query including sessionExpiryNotices, actionLabel, accessibilityLabel and verify clientParityMatrix invariants
        var (fullResponse, fullRaw, fullDoc) = await PostGraphQLAsync(client, FullCapabilitiesAndConsentQuery);
        using (fullResponse)
        using (fullDoc)
        {
            Assert.Equal(HttpStatusCode.OK, fullResponse.StatusCode);
            AssertNoCorsOrCookieHeaders(fullResponse);
            Assert.False(fullDoc.RootElement.TryGetProperty("errors", out _));
            AssertZeroCredentialAndBankBrandExposure(fullRaw);

            var data = fullDoc.RootElement.GetProperty("data");
            var capabilities = data.GetProperty("previewAccountCapabilities");
            Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetString());
            Assert.False(capabilities.GetProperty("canSignIn").GetBoolean());
            Assert.False(capabilities.GetProperty("authFlowAvailable").GetBoolean());
            Assert.Equal("memory_only", capabilities.GetProperty("storageKind").GetString());
            Assert.False(capabilities.GetProperty("pkceReady").GetBoolean());
            Assert.False(capabilities.GetProperty("osSecureStoreReady").GetBoolean());
            Assert.True(capabilities.GetProperty("pendingWiring").GetBoolean());

            var contractExpiry = contract.GetProperty("previewAccountCapabilities").GetProperty("sessionExpiryNotices");
            var actualExpiry = capabilities.GetProperty("sessionExpiryNotices");
            AssertJsonDeepEquals(contractExpiry, actualExpiry, "previewAccountCapabilities.sessionExpiryNotices");

            var contractCategories = contract.GetProperty("previewConsentDisclosures").GetProperty("categories");
            var actualCategories = data.GetProperty("previewConsentDisclosures").GetProperty("categories");
            AssertJsonDeepEquals(contractCategories, actualCategories, "previewConsentDisclosures.categories");

            var contractConsentNotices = contract.GetProperty("previewConsentDisclosures").GetProperty("boundaryNotices");
            var actualConsentNotices = data.GetProperty("previewConsentDisclosures").GetProperty("boundaryNotices");
            AssertJsonDeepEquals(contractConsentNotices, actualConsentNotices, "previewConsentDisclosures.boundaryNotices");
        }
    }

    [Theory]
    [InlineData("mutation { signIn(phone: \"+919999999999\") { token } }")]
    [InlineData("mutation { verifyOtp(code: \"123456\") { sessionStatus } }")]
    [InlineData("mutation { issueToken(scope: \"read\") { accessToken } }")]
    [InlineData("mutation { setConsent(category: \"analytics\", enabled: true) { defaultState } }")]
    [InlineData("mutation { updateConsent(category: \"marketing\", state: true) { category } }")]
    [InlineData("mutation { revokeSession { ok } }")]
    [InlineData("mutation { previewAccountCapabilities { sessionStatus } }")]
    [InlineData("mutation { previewConsentDisclosures { categories { category } } }")]
    [InlineData("subscription { previewAccountCapabilities { sessionStatus } }")]
    [InlineData("subscription { previewConsentDisclosures { categories { category } } }")]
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
    public async Task Security_ForgedAuthTokensAndHeaders_RejectedWithoutElevationOrCookies(string origin)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (postResponse, postBody, postDoc) = await PostGraphQLAsync(
            client,
            FullCapabilitiesAndConsentQuery,
            new { category = "analytics" },
            request => AttachForgedAuthMetadata(request, origin));

        using (postResponse)
        using (postDoc)
        {
            Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
            AssertNoCorsOrCookieHeaders(postResponse);
            AssertZeroCredentialAndBankBrandExposure(postBody);
            Assert.False(postDoc.RootElement.TryGetProperty("errors", out _));

            var caps = postDoc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities");
            Assert.Equal("signed_out", caps.GetProperty("sessionStatus").GetString());
            Assert.False(caps.GetProperty("canSignIn").GetBoolean());
            Assert.False(caps.GetProperty("authFlowAvailable").GetBoolean());
            Assert.Equal("memory_only", caps.GetProperty("storageKind").GetString());
            Assert.False(caps.GetProperty("pkceReady").GetBoolean());
            Assert.False(caps.GetProperty("osSecureStoreReady").GetBoolean());
            Assert.True(caps.GetProperty("pendingWiring").GetBoolean());

            var cat = Assert.Single(postDoc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures").GetProperty("categories").EnumerateArray());
            Assert.Equal("analytics", cat.GetProperty("category").GetString());
            Assert.False(cat.GetProperty("defaultState").GetBoolean());
            Assert.True(cat.GetProperty("isNonBlocking").GetBoolean());
            Assert.Equal("memory_only", cat.GetProperty("storageScope").GetString());
        }

        // Also verify HTTP GET ignores forged auth/origin headers
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var getQuery = Uri.EscapeDataString("{ previewAccountCapabilities { sessionStatus canSignIn authFlowAvailable storageKind pkceReady osSecureStoreReady pendingWiring } previewConsentDisclosures { categories { category defaultState isNonBlocking storageScope } } }");
        using var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/graphql?query={getQuery}");
        AttachForgedAuthMetadata(getRequest, origin);

        using var getResponse = await client.SendAsync(getRequest, cts.Token);
        var getBody = await getResponse.Content.ReadAsStringAsync(cts.Token);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        AssertNoCorsOrCookieHeaders(getResponse);
        AssertZeroCredentialAndBankBrandExposure(getBody);

        using var getDoc = JsonDocument.Parse(getBody);
        Assert.False(getDoc.RootElement.TryGetProperty("errors", out _));
        Assert.False(getDoc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities").GetProperty("canSignIn").GetBoolean());
        Assert.All(
            getDoc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures").GetProperty("categories").EnumerateArray(),
            item => Assert.False(item.GetProperty("defaultState").GetBoolean()));
    }

    [Theory]
    [InlineData("{ previewAccountCapabilities(token: \"Bearer forged\") { sessionStatus } }")]
    [InlineData("{ previewAccountCapabilities(accessToken: \"forged\") { canSignIn } }")]
    [InlineData("{ previewAccountCapabilities(userId: \"forged\") { canSignIn } }")]
    [InlineData("{ previewAccountCapabilities { sessionStatus accessToken jwtToken refreshToken idToken password secretKey } }")]
    [InlineData("{ previewAccountCapabilities { boundaryNotices { accessToken } } }")]
    [InlineData("{ previewConsentDisclosures(token: \"forged\") { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures(enableTelemetry: true) { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures(persistConsent: true) { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures { accessToken jwtToken password secretKey } }")]
    [InlineData("{ previewConsentDisclosures { categories { apiKey secretKey } } }")]
    public async Task Security_ForbiddenGraphQLTokenArgsAndFields_Rejected(string rejectedQuery)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (response, _, doc) = await PostGraphQLAsync(client, rejectedQuery);
        using (response)
        using (doc)
        {
            AssertNoCorsOrCookieHeaders(response);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
        }
    }

    [Theory]
    [InlineData("", "INVALID_CONSENT_CATEGORY")]
    [InlineData("   ", "INVALID_CONSENT_CATEGORY")]
    [InlineData("telemetry", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("Analytics", "UNKNOWN_CONSENT_CATEGORY")]
    [InlineData("analytics;DROP TABLE", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("<script>alert(1)</script>", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("bearer forged_token", "MALFORMED_CONSENT_CATEGORY")]
    [InlineData("jwt_token", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("access_token", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("password", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("secret_key", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("hdfc", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("sbi", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("icici", "FORBIDDEN_CATEGORY_VALUE")]
    [InlineData("kotak", "FORBIDDEN_CATEGORY_VALUE")]
    public async Task Security_HostileConsentCategoryInputs_RejectedWithoutEchoingSecrets(
        string hostileCategory,
        string expectedCode)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (response, rawBody, doc) = await PostGraphQLAsync(
            client,
            FullCapabilitiesAndConsentQuery,
            new { category = hostileCategory });

        using (response)
        using (doc)
        {
            AssertNoCorsOrCookieHeaders(response);
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            Assert.Equal(expectedCode, error.GetProperty("extensions").GetProperty("code").GetString());
            Assert.Equal("category", error.GetProperty("extensions").GetProperty("field").GetString());
            if (!string.IsNullOrWhiteSpace(hostileCategory) && expectedCode != "UNKNOWN_CONSENT_CATEGORY")
            {
                Assert.DoesNotContain(hostileCategory, error.GetProperty("message").GetString()!, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public async Task SyntheticProvenance_AndG0ToG5DeliveryGates_PreservedAcrossDomainAndLiveHttp()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var invariants = contractDoc.RootElement.GetProperty("syntheticProvenanceAndSecurityInvariants");

        var expectedProvenance = invariants.GetProperty("immutableSyntheticProvenance");
        Assert.Equal(expectedProvenance.GetProperty("isSynthetic").GetBoolean(), PreviewAccountConsentRead.DefaultProvenance.IsSynthetic);
        Assert.Equal(expectedProvenance.GetProperty("isVerifiedSource").GetBoolean(), PreviewAccountConsentRead.DefaultProvenance.IsVerifiedSource);
        Assert.Equal(expectedProvenance.GetProperty("provenanceStatus").GetString(), PreviewAccountConsentRead.DefaultProvenance.ProvenanceStatus);
        Assert.Equal(expectedProvenance.GetProperty("isReadOnlyPreview").GetBoolean(), PreviewAccountConsentRead.DefaultProvenance.IsReadOnlyPreview);
        Assert.Equal(expectedProvenance.GetProperty("notes").GetString(), PreviewAccountConsentRead.DefaultProvenance.Notes);

        var expectedSession = invariants.GetProperty("zeroSessionTokenIssuance");
        Assert.Equal(expectedSession.GetProperty("enforced").GetBoolean(), PreviewAccountConsentRead.DefaultSessionSecurity.Enforced);
        Assert.Null(PreviewAccountConsentRead.DefaultSessionSecurity.Session);
        Assert.Null(PreviewAccountConsentRead.DefaultSessionSecurity.Token);
        Assert.False(PreviewAccountConsentRead.DefaultSessionSecurity.AllowBearerTokens);
        Assert.False(PreviewAccountConsentRead.DefaultSessionSecurity.AllowSessionCookies);
        Assert.False(PreviewAccountConsentRead.DefaultSessionSecurity.AllowJwtTokens);

        var expectedMutation = invariants.GetProperty("zeroMutationTokens");
        Assert.Equal(expectedMutation.GetProperty("enforced").GetBoolean(), PreviewAccountConsentRead.DefaultMutationSecurity.Enforced);
        Assert.False(PreviewAccountConsentRead.DefaultMutationSecurity.MutationsAllowed);
        Assert.False(PreviewAccountConsentRead.DefaultMutationSecurity.SubscriptionsAllowed);
        Assert.False(PreviewAccountConsentRead.DefaultMutationSecurity.AllowWriteTokens);
        Assert.False(PreviewAccountConsentRead.DefaultMutationSecurity.CsrfSessionElevation);

        Assert.True(invariants.GetProperty("noHumanGateWaiver").GetBoolean());
        var expectedGates = invariants.GetProperty("preservedDeliveryGates").EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], expectedGates);
        Assert.Equal(PreviewAccountConsentConstants.PreservedDeliveryGates.ToArray(), expectedGates);

        var (client, _, _) = CreateLoopbackClient("Production");
        var (response, rawBody, doc) = await PostGraphQLAsync(client, FullCapabilitiesAndConsentQuery);
        using (response)
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            AssertZeroCredentialAndBankBrandExposure(rawBody);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var data = doc.RootElement.GetProperty("data");
            var caps = data.GetProperty("previewAccountCapabilities");
            var boundaryNotices = caps.GetProperty("boundaryNotices");
            Assert.Contains("G0-G5", boundaryNotices.GetProperty("helpWiringNotice").GetString()!, StringComparison.Ordinal);
            Assert.Contains("pending human gates", boundaryNotices.GetProperty("authFlowBlockedMessage").GetString()!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("G0-G5", caps.GetProperty("sessionExpiryNotices").GetProperty("noRevocationClaim").GetString()!, StringComparison.Ordinal);

            var consentNotices = data.GetProperty("previewConsentDisclosures").GetProperty("boundaryNotices");
            Assert.Contains("does not imply bank or account permission", consentNotices.GetProperty("toggleDoesNotImplyBankPermission").GetString()!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("no analytics, marketing, or external financial providers are activated", consentNotices.GetProperty("noTelemetryActivated").GetString()!, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Boundary_OversizedAccountConsentPayload_RejectedUnder500()
    {
        var (client, _, _) = CreateLoopbackClient();
        var hugeCategory = new string('a', LocalOnlyHost.MaxRequestBodyBytes + 1024);

        var response = await client.PostAsJsonAsync(
            "/graphql",
            new
            {
                query = FullCapabilitiesAndConsentQuery,
                variables = new { category = hugeCategory }
            });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True((int)response.StatusCode < 500, $"Expected non-500 status code: {response.StatusCode}");
        AssertNoCorsOrCookieHeaders(response);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Regression_AllNineEndpoints_DF_BE_001_Through_030_ExecuteTogetherAndConcurrently()
    {
        var (client, _, _) = CreateLoopbackClient();

        async Task AssertCompoundSuccessAsync()
        {
            var (response, rawBody, doc) = await PostGraphQLAsync(
                client,
                AllNineEndpointsCompoundQuery,
                new
                {
                    knownSourceId = "fixture-housing-loan",
                    draftLabel = "Compound Regression Draft",
                    draftPaise = "2000000",
                    draftDate = "2026-12-25",
                    consentCategory = "analytics"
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
                Assert.All(sources.GetProperty("items").EnumerateArray(), item =>
                {
                    Assert.False(item.GetProperty("isVerifiedSource").GetBoolean());
                    Assert.True(item.GetProperty("isSynthetic").GetBoolean());
                });

                // 3. previewSourceById (DF-BE-019)
                var known = data.GetProperty("knownSource");
                Assert.True(known.GetProperty("isSynthetic").GetBoolean());
                Assert.True(known.GetProperty("isReadOnlyPreview").GetBoolean());
                Assert.Equal("fixture-housing-loan", known.GetProperty("item").GetProperty("id").GetString());
                Assert.False(known.GetProperty("provenance").GetProperty("isVerifiedSource").GetBoolean());
                Assert.Equal("synthetic_preview", known.GetProperty("provenance").GetProperty("provenanceStatus").GetString());

                // 4. previewUpcomingDue (DF-BE-020)
                var upcoming = data.GetProperty("previewUpcomingDue");
                Assert.True(upcoming.GetProperty("isPreviewMode").GetBoolean());
                Assert.True(upcoming.GetProperty("isSynthetic").GetBoolean());
                Assert.True(upcoming.GetProperty("isReadOnlyPreview").GetBoolean());
                Assert.Equal(3, upcoming.GetProperty("totalCount").GetInt32());

                // 5. previewActivity (DF-BE-021)
                var activity = data.GetProperty("previewActivity");
                Assert.True(activity.GetProperty("isSynthetic").GetBoolean());
                Assert.True(activity.GetProperty("isReadOnlyPreview").GetBoolean());
                Assert.Equal(4, activity.GetProperty("totalCount").GetInt32());

                // 6. validateDebtEntryDraftPreview (DF-BE-024)
                var draft = data.GetProperty("validateDebtEntryDraftPreview");
                Assert.True(draft.GetProperty("isValid").GetBoolean());
                Assert.Equal("Compound Regression Draft", draft.GetProperty("label").GetString());
                Assert.Equal("2000000", draft.GetProperty("amountPaise").GetString());
                Assert.Equal("₹20,000.00", draft.GetProperty("formattedAmount").GetString());
                Assert.True(draft.GetProperty("isSynthetic").GetBoolean());
                Assert.True(draft.GetProperty("isReadOnlyPreview").GetBoolean());
                Assert.True(draft.GetProperty("isNonTransactional").GetBoolean());

                // 7. previewPayoffSummary (DF-BE-025)
                var summary = data.GetProperty("previewPayoffSummary");
                Assert.Equal("INR", summary.GetProperty("currency").GetString());
                Assert.Equal("47000000", summary.GetProperty("totalOutstandingPaise").GetString());
                Assert.Equal("₹4,70,000.00", summary.GetProperty("formattedTotalOutstanding").GetString());
                Assert.Equal(5, summary.GetProperty("totalCombinedCount").GetInt32());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("projectionStatus").GetString());
                Assert.Equal(JsonValueKind.Null, summary.GetProperty("projectedDebtFreeDate").ValueKind);
                Assert.Equal("UNAVAILABLE", summary.GetProperty("aprStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("creditScoreStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("bureauScoreStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("strategyRecommendation").GetString());
                Assert.True(summary.GetProperty("isSynthetic").GetBoolean());
                Assert.Equal("synthetic_preview", summary.GetProperty("provenanceStatus").GetString());

                // 8. previewAccountCapabilities (DF-BE-029)
                var capabilities = data.GetProperty("previewAccountCapabilities");
                Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetString());
                Assert.False(capabilities.GetProperty("canSignIn").GetBoolean());
                Assert.False(capabilities.GetProperty("authFlowAvailable").GetBoolean());
                Assert.Equal("memory_only", capabilities.GetProperty("storageKind").GetString());
                Assert.False(capabilities.GetProperty("pkceReady").GetBoolean());
                Assert.False(capabilities.GetProperty("osSecureStoreReady").GetBoolean());
                Assert.True(capabilities.GetProperty("pendingWiring").GetBoolean());
                Assert.Contains("G0-G5", capabilities.GetProperty("boundaryNotices").GetProperty("helpWiringNotice").GetString()!, StringComparison.Ordinal);
                Assert.Contains("G0-G5", capabilities.GetProperty("sessionExpiryNotices").GetProperty("noRevocationClaim").GetString()!, StringComparison.Ordinal);

                // 9. previewConsentDisclosures (DF-BE-030)
                var disclosures = data.GetProperty("previewConsentDisclosures");
                var category = Assert.Single(disclosures.GetProperty("categories").EnumerateArray());
                Assert.Equal("analytics", category.GetProperty("category").GetString());
                Assert.False(category.GetProperty("defaultState").GetBoolean());
                Assert.True(category.GetProperty("isNonBlocking").GetBoolean());
                Assert.Equal("memory_only", category.GetProperty("storageScope").GetString());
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
