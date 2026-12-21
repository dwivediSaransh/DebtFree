using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using DebtFree.Application;
using DebtFree.Domain;
using DebtFree.Infrastructure;
using HotChocolate.Execution;
using HotChocolate.Types;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewDraftAndSummaryParityTests : IDisposable
{
    private const string ValidateDraftQuery = """
        query ValidateDebtEntryDraftPreview($label: String, $amountPaise: String, $dueDate: String, $currency: String) {
          validateDebtEntryDraftPreview(label: $label, amountPaise: $amountPaise, dueDate: $dueDate, currency: $currency) {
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
              accessibilityMessage
            }
          }
        }
        """;

    private const string PayoffSummaryQuery = """
        query PreviewPayoffSummary($scenario: String, $includeDrafts: Boolean, $referenceDate: String) {
          previewPayoffSummary(scenario: $scenario, includeDrafts: $includeDrafts, referenceDate: $referenceDate) {
            currency
            totalOutstandingPaise
            formattedTotalOutstanding
            totalDraftCount
            totalSourceCount
            totalCombinedCount
            earliestDueDate
            earliestDueDateDisplay
            isEarliestDateUnknown
            overdueCount
            projectionStatus
            projectedDebtFreeDate
            projectedDebtFreeDateDisplay
            estimatedInterestPaise
            estimatedInterestDisplay
            aprStatus
            creditScoreStatus
            bureauScoreStatus
            strategyRecommendation
            recommendationNotice
            isSynthetic
            isReadOnlyPreview
            boundaryNotice
            provenanceStatus
          }
        }
        """;

    private const string AllSevenQueriesDocument = """
        query AllSevenQueriesParity($knownSourceId: String!, $draftLabel: String, $draftPaise: String, $draftDate: String) {
          overview {
            currency
            totalOutstandingPaise
            asOf
            source
          }
          previewSources(limit: 10, offset: 0) {
            totalCount
            isSynthetic
            isReadOnlyPreview
            items {
              id
              name
              currency
              outstandingPaise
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
            totalCount
            isSynthetic
            isReadOnlyPreview
            items {
              id
              actionKind
              currency
              isSynthetic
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
              accessibilityMessage
            }
          }
          previewPayoffSummary(scenario: "sample_aggregate", includeDrafts: true, referenceDate: "2026-11-18") {
            currency
            totalOutstandingPaise
            formattedTotalOutstanding
            totalDraftCount
            totalSourceCount
            totalCombinedCount
            earliestDueDate
            earliestDueDateDisplay
            isEarliestDateUnknown
            overdueCount
            projectionStatus
            projectedDebtFreeDate
            projectedDebtFreeDateDisplay
            estimatedInterestPaise
            estimatedInterestDisplay
            aprStatus
            creditScoreStatus
            bureauScoreStatus
            strategyRecommendation
            recommendationNotice
            isSynthetic
            isReadOnlyPreview
            boundaryNotice
            provenanceStatus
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
        Assert.True(uri.Port > 0);
        return (client, uri, factory);
    }

    private static async Task<(HttpStatusCode StatusCode, string RawBody, JsonDocument Document)> PostGraphQLAsync(
        HttpClient client,
        string query,
        object? variables = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var payload = variables is null ? (object)new { query } : new { query, variables };
        var response = await client.PostAsJsonAsync("/graphql", payload, cts.Token);
        var rawBody = await response.Content.ReadAsStringAsync(cts.Token);
        Assert.True((int)response.StatusCode < 500, $"Unexpected 5xx status {(int)response.StatusCode}: {rawBody}");
        Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        return (response.StatusCode, rawBody, JsonDocument.Parse(rawBody));
    }

    private static string FindContractPath()
    {
        var candidate = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_DRAFT_AND_SUMMARY_CONTRACT.json");
        return File.Exists(candidate) ? candidate : throw new FileNotFoundException("Bundled preview contract missing.", candidate);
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

    private static void AttachForgedPrincipalMetadata(HttpRequestMessage request, string origin = "https://attacker.example")
    {
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("Referer", "https://attacker.example/steal");
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer forged-principal-jwt-token-999");
        request.Headers.TryAddWithoutValidation("Cookie", "__Host-debtfree_session=forged-session-token; debtfree_csrf=forged-csrf-token");
        request.Headers.TryAddWithoutValidation("X-CSRF-Token", "forged-csrf-token");
        request.Headers.TryAddWithoutValidation("x-app-slug", "debt-free");
        request.Headers.TryAddWithoutValidation("x-client-platform", "web");
        request.Headers.TryAddWithoutValidation("x-device-id", "attacker-device-001");
        request.Headers.TryAddWithoutValidation("x-device-name", "attacker-host");
        request.Headers.TryAddWithoutValidation("x-app-version", "9.9.9");
        request.Headers.TryAddWithoutValidation("x-user-id", "forged-user-id-999");
        request.Headers.TryAddWithoutValidation("x-tenant-id", "forged-tenant-999");
        request.Headers.TryAddWithoutValidation("x-linked-account-id", "forged-account-999");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "203.0.113.195");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Host", "attacker.example");
    }

    private static void AssertNoCorsOrCookieGrant(HttpResponseMessage response)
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

    [Fact]
    public async Task ContractParity_LiveSchemaMatchesContractJson_StrictTypesAndForbiddenTokens()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contract = contractDoc.RootElement;

        var (_, _, factory) = CreateLoopbackClient();

        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        Assert.Null(schema.MutationType);
        Assert.Null(schema.SubscriptionType);

        var contractTypes = contract.GetProperty("graphqlTypes").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
        var liveObjectTypes = schema.Types
            .OfType<IObjectType>()
            .Where(t => !t.Name.StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(t => t.Name, StringComparer.Ordinal);

        foreach (var typeName in contractTypes.Keys)
        {
            Assert.Contains(typeName, liveObjectTypes.Keys);
        }

        var forbiddenTokens = new[]
        {
            "mutation", "subscription", "auth", "login", "otp", "token", "session",
            "consent", "provider", "bank", "account", "payment", "pay", "debt",
            "upload", "import", "admin", "user", "delete", "create", "update",
            "write", "schedule", "password", "secret"
        };

        var approvedExceptions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "validateDebtEntryDraftPreview",
            "previewPayoffSummary",
            "PreviewPayoffSummaryResult",
            "projectedDebtFreeDate",
            "projectedDebtFreeDateDisplay"
        };

        foreach (var (typeName, typeDef) in contractTypes)
        {
            var liveType = liveObjectTypes[typeName];
            var expectedFields = typeDef.GetProperty("fields").EnumerateObject()
                .ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);
            var liveFields = liveType.Fields
                .Where(f => !f.IsIntrospectionField)
                .ToDictionary(f => f.Name, f => FormatHotChocolateType(f.Type), StringComparer.Ordinal);

            if (typeName == "Query")
            {
                foreach (var fieldName in expectedFields.Keys)
                {
                    Assert.Contains(fieldName, liveFields.Keys);
                    Assert.Equal(expectedFields[fieldName], liveFields[fieldName]);
                }
            }
            else
            {
                Assert.Equal(
                    expectedFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                    liveFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

                foreach (var (fieldName, expectedTypeString) in expectedFields)
                {
                    Assert.Equal(expectedTypeString, liveFields[fieldName]);
                    if (!approvedExceptions.Contains(fieldName))
                    {
                        foreach (var token in forbiddenTokens)
                        {
                            Assert.False(
                                fieldName.Contains(token, StringComparison.OrdinalIgnoreCase),
                                $"Forbidden token '{token}' found in {typeName}.{fieldName}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_ValidDraft_MatchesContractWireFormatAndProvenance()
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "  Personal Loan Draft  ",
                amountPaise = "1500000",
                dueDate = "2026-12-15",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal("Personal Loan Draft", result.GetProperty("label").GetString());
            Assert.Equal("INR", result.GetProperty("currency").GetString());
            Assert.Equal("1500000", result.GetProperty("amountPaise").GetString());
            Assert.Equal("₹15,000.00", result.GetProperty("formattedAmount").GetString());
            Assert.Equal("2026-12-15", result.GetProperty("dueDate").GetString());
            Assert.Equal("15 Dec 2026", result.GetProperty("dueDateDisplay").GetString());
            Assert.False(result.GetProperty("isDateUnknown").GetBoolean());
            Assert.False(result.GetProperty("isOverdue").GetBoolean());
            Assert.True(result.GetProperty("isSynthetic").GetBoolean());
            Assert.True(result.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.True(result.GetProperty("isNonTransactional").GetBoolean());
            Assert.Equal(PreviewDraftConstants.SampleDraftNotice, result.GetProperty("boundaryNotice").GetString());
            Assert.Empty(result.GetProperty("errors").EnumerateArray());

            Assert.DoesNotContain("forged", rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Loopback_PreviewPayoffSummary_AllContractScenarios_MatchExactTotalsAndUnavailableStates()
    {
        var (client, _, _) = CreateLoopbackClient();

        var scenarios = new[]
        {
            new { Name = "sample_aggregate", ExpectedTotal = (string?)"47000000", FormattedTotal = "₹4,70,000.00", Drafts = 2, Sources = 3, Overdue = 0 },
            new { Name = "zero_drafts", ExpectedTotal = (string?)"42000000", FormattedTotal = "₹4,20,000.00", Drafts = 0, Sources = 3, Overdue = 0 },
            new { Name = "high_balance", ExpectedTotal = (string?)"950000000000000000", FormattedTotal = "₹9,50,00,00,00,00,00,000.00", Drafts = 1, Sources = 1, Overdue = 0 },
            new { Name = "missing_amounts", ExpectedTotal = (string?)null, FormattedTotal = "Not available", Drafts = 1, Sources = 2, Overdue = 0 },
            new { Name = "sample_empty", ExpectedTotal = (string?)null, FormattedTotal = "Not available", Drafts = 0, Sources = 0, Overdue = 0 }
        };

        foreach (var sc in scenarios)
        {
            var (statusCode, _, doc) = await PostGraphQLAsync(
                client,
                PayoffSummaryQuery,
                new { scenario = sc.Name, includeDrafts = true, referenceDate = "2026-11-18" });

            using (doc)
            {
                Assert.Equal(HttpStatusCode.OK, statusCode);
                Assert.False(doc.RootElement.TryGetProperty("errors", out _));

                var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");
                Assert.Equal("INR", summary.GetProperty("currency").GetString());

                if (sc.ExpectedTotal is null)
                {
                    Assert.Equal(JsonValueKind.Null, summary.GetProperty("totalOutstandingPaise").ValueKind);
                }
                else
                {
                    Assert.Equal(sc.ExpectedTotal, summary.GetProperty("totalOutstandingPaise").GetString());
                }

                Assert.Equal(sc.FormattedTotal, summary.GetProperty("formattedTotalOutstanding").GetString());
                Assert.Equal(sc.Drafts, summary.GetProperty("totalDraftCount").GetInt32());
                Assert.Equal(sc.Sources, summary.GetProperty("totalSourceCount").GetInt32());
                Assert.Equal(sc.Drafts + sc.Sources, summary.GetProperty("totalCombinedCount").GetInt32());
                Assert.Equal(sc.Overdue, summary.GetProperty("overdueCount").GetInt32());

                // Contract Invariants: Explicit UNAVAILABLE states must never be coerced or omitted.
                Assert.Equal("UNAVAILABLE", summary.GetProperty("projectionStatus").GetString());
                Assert.Equal(JsonValueKind.Null, summary.GetProperty("projectedDebtFreeDate").ValueKind);
                Assert.Equal("Unavailable in local preview", summary.GetProperty("projectedDebtFreeDateDisplay").GetString());
                Assert.Equal(JsonValueKind.Null, summary.GetProperty("estimatedInterestPaise").ValueKind);
                Assert.Equal("Unavailable in local preview", summary.GetProperty("estimatedInterestDisplay").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("aprStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("creditScoreStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("bureauScoreStatus").GetString());
                Assert.Equal("UNAVAILABLE", summary.GetProperty("strategyRecommendation").GetString());
                Assert.Equal(PreviewDraftConstants.RecommendationNotice, summary.GetProperty("recommendationNotice").GetString());

                Assert.True(summary.GetProperty("isSynthetic").GetBoolean());
                Assert.True(summary.GetProperty("isReadOnlyPreview").GetBoolean());
                Assert.Equal(PreviewDraftConstants.SummaryBoundaryNotice, summary.GetProperty("boundaryNotice").GetString());
                Assert.Equal("synthetic_preview", summary.GetProperty("provenanceStatus").GetString());
            }
        }
    }

    [Fact]
    public async Task Loopback_PreviewPayoffSummary_IncludeDraftsFalse_ExcludesDraftItems()
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            PayoffSummaryQuery,
            new { scenario = "sample_aggregate", includeDrafts = false, referenceDate = "2026-11-18" });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");
            Assert.Equal(0, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal("42000000", summary.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal("₹4,20,000.00", summary.GetProperty("formattedTotalOutstanding").GetString());
        }
    }

    [Theory]
    [InlineData("https://attacker.example")]
    [InlineData("http://evil.localhost:3000")]
    [InlineData("null")]
    public async Task Security_ForgedPrincipalHeaders_RejectedWithoutSessionOrCorsGrant(string origin)
    {
        var (client, _, _) = CreateLoopbackClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = JsonContent.Create(new
            {
                query = ValidateDraftQuery,
                variables = new
                {
                    label = "Test Draft",
                    amountPaise = "100000",
                    dueDate = "2026-12-01",
                    currency = "INR"
                }
            })
        };
        AttachForgedPrincipalMetadata(request, origin);

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNoCorsOrCookieGrant(response);

        Assert.DoesNotContain("forged-principal-jwt-token", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-session-token", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-user-id", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-account", body, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(body);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var result = doc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
        Assert.True(result.GetProperty("isValid").GetBoolean());
        Assert.True(result.GetProperty("isSynthetic").GetBoolean());
    }

    [Theory]
    [InlineData("mutation { createDraft(label: \"New Draft\", amount: \"1000\") { id } }")]
    [InlineData("mutation { deleteDebt(id: \"123\") { success } }")]
    [InlineData("mutation { updateAccount(name: \"Hacked\") { id } }")]
    [InlineData("mutation { submitPayment(amountPaise: \"1000\") { receipt } }")]
    public async Task Security_GraphQLMutations_StrictlyRejectedBySchema(string mutationQuery)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(client, mutationQuery);
        using (doc)
        {
            Assert.True((int)statusCode < 500);
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("1234 5678 9012", "rejected_pii", "Aadhaar")]
    [InlineData("ABCDE1234F", "rejected_pii", "PAN")]
    [InlineData("+91 9876543210", "rejected_pii", "phone")]
    [InlineData("attacker@phishing.example", "rejected_pii", "email")]
    [InlineData("password: SuperSecretPassword123!", "rejected_pii", "credential")]
    [InlineData("token=xyz987654", "rejected_pii", "credential")]
    [InlineData("HDFC Bank Personal Loan", "rejected_pii", "bank brand")]
    [InlineData("SBI Credit Card Due", "rejected_pii", "bank brand")]
    [InlineData("ICICI Home Loan", "rejected_pii", "bank brand")]
    [InlineData("Bad\x00Label", "invalid_format", "control characters")]
    [InlineData("<script>alert('xss')</script>", "invalid_format", "script markup")]
    public async Task Validation_HostileAndPIIInputs_RejectedWithStructuredErrors(
        string hostileLabel,
        string expectedCode,
        string scenarioName)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = hostileLabel,
                amountPaise = "50000",
                dueDate = "2026-12-01",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matchingError = errors.FirstOrDefault(e =>
                e.GetProperty("field").GetString() == "label" &&
                e.GetProperty("code").GetString() == expectedCode);

            Assert.True(matchingError.ValueKind != JsonValueKind.Undefined,
                $"Expected error code '{expectedCode}' for scenario '{scenarioName}', but got: {rawBody}");

            // Verify hostile payload is never echoed back in field errors.
            Assert.DoesNotContain(hostileLabel, matchingError.GetProperty("message").GetString()!, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("-50000", "negative")]
    [InlineData("0", "zero")]
    [InlineData("1000000000000000000", "overflow")] // 19 digits (exceeds max 18 digits)
    [InlineData("100.50", "decimal")]
    [InlineData("15000.5", "decimal")]
    [InlineData("abc", "invalid")]
    [InlineData("12a34", "invalid")]
    [InlineData("1e5", "invalid")]
    [InlineData("", "blank")]
    [InlineData("   ", "blank")]
    [InlineData(null, "blank")]
    public async Task Validation_OversizedAndMalformedPaiseInputs_RejectedWithStructuredErrors(
        string? amountInput,
        string expectedCode)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Valid Creditor",
                amountPaise = amountInput,
                dueDate = "2026-12-01",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matchingError = errors.FirstOrDefault(e =>
                e.GetProperty("field").GetString() == "amount" &&
                e.GetProperty("code").GetString() == expectedCode);

            Assert.True(matchingError.ValueKind != JsonValueKind.Undefined,
                $"Expected amount error code '{expectedCode}', got: {rawBody}");
        }
    }

    [Theory]
    [InlineData("2026-02-30", "invalid_date")]
    [InlineData("2026-13-45", "invalid_date")]
    [InlineData("1899-12-31", "invalid_date")]
    [InlineData("2101-01-01", "invalid_date")]
    [InlineData("15-12-2026", "invalid_format")]
    [InlineData("2026/12/15", "invalid_format")]
    [InlineData("invalid-date", "invalid_format")]
    public async Task Validation_MalformedDueDates_RejectedWithStructuredErrors(
        string invalidDueDate,
        string expectedCode)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Valid Creditor",
                amountPaise = "50000",
                dueDate = invalidDueDate,
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matchingError = errors.FirstOrDefault(e =>
                e.GetProperty("field").GetString() == "dueDate" &&
                e.GetProperty("code").GetString() == expectedCode);

            Assert.True(matchingError.ValueKind != JsonValueKind.Undefined,
                $"Expected dueDate error code '{expectedCode}' for '{invalidDueDate}', got: {rawBody}");
        }
    }

    [Fact]
    public async Task NullPreservation_OmittedDueDateAndMissingAmounts_PreserveNullAndNotSpecified()
    {
        var (client, _, _) = CreateLoopbackClient();

        // 1. Omitted dueDate in validateDebtEntryDraftPreview
        var (statusCode1, _, doc1) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Personal Loan No Due Date",
                amountPaise = "2500000",
                dueDate = (string?)null,
                currency = "INR"
            });

        using (doc1)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode1);
            var result = doc1.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("dueDate").ValueKind);
            Assert.Equal("Not specified", result.GetProperty("dueDateDisplay").GetString());
            Assert.True(result.GetProperty("isDateUnknown").GetBoolean());
            Assert.False(result.GetProperty("isOverdue").GetBoolean()); // Must NOT become overdue!
            Assert.Empty(result.GetProperty("errors").EnumerateArray());
        }

        // 2. Missing amounts in previewPayoffSummary
        var (statusCode2, _, doc2) = await PostGraphQLAsync(
            client,
            PayoffSummaryQuery,
            new { scenario = "missing_amounts", includeDrafts = true, referenceDate = "2026-11-18" });

        using (doc2)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode2);
            var summary = doc2.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");
            Assert.Equal(JsonValueKind.Null, summary.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal("Not available", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(1, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(2, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalCombinedCount").GetInt32());
        }
    }

    [Fact]
    public async Task Boundary_ExcessivePayloadSize_ReturnsErrorNot500()
    {
        var (client, _, _) = CreateLoopbackClient();

        var hugeLabel = new string('x', 32768);
        var payload = new
        {
            query = ValidateDraftQuery,
            variables = new
            {
                label = hugeLabel,
                amountPaise = "100000",
                dueDate = "2026-12-01",
                currency = "INR"
            }
        };

        var response = await client.PostAsJsonAsync("/graphql", payload);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True((int)response.StatusCode < 500, $"Expected non-500 status code: {response.StatusCode}");
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Regression_AllSevenQueries_ExecuteConcurrentlyWithoutInterferenceOrStatePollution()
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(
            client,
            AllSevenQueriesDocument,
            new
            {
                knownSourceId = "fixture-housing-loan",
                draftLabel = "Compound Query Draft",
                draftPaise = "2000000",
                draftDate = "2026-12-25"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var data = doc.RootElement.GetProperty("data");

            // 1. Overview (DF-BE-001..004)
            var overview = data.GetProperty("overview");
            Assert.Equal("INR", overview.GetProperty("currency").GetString());
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal("unavailable", overview.GetProperty("source").GetString());

            // 2. PreviewSources (DF-BE-012..016)
            var sources = data.GetProperty("previewSources");
            Assert.True(sources.GetProperty("isSynthetic").GetBoolean());
            Assert.True(sources.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.True(sources.GetProperty("totalCount").GetInt32() > 0);

            // 3. PreviewSourceById (DF-BE-017)
            var known = data.GetProperty("knownSource");
            Assert.True(known.GetProperty("isSynthetic").GetBoolean());
            Assert.Equal("fixture-housing-loan", known.GetProperty("item").GetProperty("id").GetString());

            // 4. PreviewUpcomingDue (DF-BE-018..020)
            var upcoming = data.GetProperty("previewUpcomingDue");
            Assert.True(upcoming.GetProperty("isPreviewMode").GetBoolean());
            Assert.True(upcoming.GetProperty("isSynthetic").GetBoolean());

            // 5. PreviewActivity (DF-BE-021)
            var activity = data.GetProperty("previewActivity");
            Assert.True(activity.GetProperty("isSynthetic").GetBoolean());
            Assert.True(activity.GetProperty("totalCount").GetInt32() > 0);

            // 6. ValidateDebtEntryDraftPreview (DF-BE-024)
            var draftResult = data.GetProperty("validateDebtEntryDraftPreview");
            Assert.True(draftResult.GetProperty("isValid").GetBoolean());
            Assert.Equal("Compound Query Draft", draftResult.GetProperty("label").GetString());
            Assert.Equal("2000000", draftResult.GetProperty("amountPaise").GetString());
            Assert.Equal("₹20,000.00", draftResult.GetProperty("formattedAmount").GetString());
            Assert.True(draftResult.GetProperty("isSynthetic").GetBoolean());
            Assert.True(draftResult.GetProperty("isNonTransactional").GetBoolean());

            // 7. PreviewPayoffSummary (DF-BE-025)
            var summary = data.GetProperty("previewPayoffSummary");
            Assert.Equal("INR", summary.GetProperty("currency").GetString());
            Assert.Equal("47000000", summary.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal("₹4,70,000.00", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal("UNAVAILABLE", summary.GetProperty("projectionStatus").GetString());
            Assert.True(summary.GetProperty("isSynthetic").GetBoolean());
            Assert.Equal("synthetic_preview", summary.GetProperty("provenanceStatus").GetString());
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
