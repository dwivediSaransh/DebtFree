using System.Globalization;
using System.Net;
using System.Net.Http.Json;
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

public class PreviewActivityAndContractParityTests : IDisposable
{
    private const string Sentinel = "PRIVATE_ACTIVITY_TIMELINE_SENTINEL";

    private const string PreviewActivityQuery = """
        query PreviewActivity($limit: Int, $offset: Int, $sortOrder: String, $scenario: String) {
          previewActivity(limit: $limit, offset: $offset, sortOrder: $sortOrder, scenario: $scenario) {
            scenario
            sortOrder
            timelineStateKind
            foundationStatus
            statusLabel
            stateBadge
            stateExplanation
            accessibleStateCopy
            totalCount
            limit
            offset
            hasMore
            datedCount
            unknownDateCount
            isSynthetic
            isReadOnlyPreview
            readOnlyNotice
            items {
              id
              syntheticId
              sampleBadge
              actionKind
              actionKindLabel
              label
              detail
              fixtureTimestamp
              timestampDisplay
              isTimestampUnknown
              dateStatusLabel
              currency
              amountPaise
              monetaryLabel
              isAmountUnknown
              provenanceLabel
              boundaryNotice
              accessibleSummary
              isSynthetic
              isNonTransactional
            }
          }
        }
        """;

    private const string AllFiveQueriesDocument = """
        query CrossClientContractParity($knownId: String!, $unknownId: String!) {
          overview {
            currency
            totalOutstandingPaise
            asOf
            source
          }
          previewSources(limit: 20, offset: 0) {
            totalCount
            limit
            offset
            hasMore
            statusSlug
            displayStatus
            coverageNotice
            countInferred
            isSynthetic
            isReadOnlyPreview
            items {
              id
              name
              category
              currency
              outstandingPaise
              minimumDuePaise
              asOfDate
              statusText
              interestRateLabel
              boundaryNote
              details
              isSample
              sampleLabel
              sampleDisplayName
              isVerifiedSource
              verificationStatus
              provenanceStatus
              isSynthetic
            }
          }
          knownSource: previewSourceById(id: $knownId) {
            isSynthetic
            isReadOnlyPreview
            item {
              id
              name
              category
              currency
              outstandingPaise
              minimumDuePaise
              asOfDate
              isVerifiedSource
              verificationStatus
              provenanceStatus
              isSynthetic
            }
            provenance {
              fixtureId
              sourcePurpose
              asOfDate
              asOfDisplay
              limitations
              isVerifiedSource
              verificationStatus
              provenanceStatus
              amountOverview {
                currency
                totalOutstandingPaise
                asOf
                source
              }
            }
          }
          unknownSource: previewSourceById(id: $unknownId) {
            isSynthetic
          }
          previewUpcomingDue(limit: 20, referenceDate: "2026-11-18", scenario: "sample_list") {
            isPreviewMode
            scenario
            dueStateKind
            foundationStatus
            statusLabel
            stateBadge
            stateExplanation
            accessibleStateCopy
            referenceDate
            referenceDateDisplay
            totalCount
            hasMore
            knownDateCount
            unknownCount
            overdueCount
            isSynthetic
            isReadOnlyPreview
            actionsUnavailableNotice
            items {
              id
              label
              category
              currency
              dueDate
              dueDateDisplay
              isDateUnknown
              temporalStatus
              isOverdue
              daysPastReference
              pastDueContextLabel
              dueStatusLabel
              accessibleSummary
              amountPaise
              amountDisplay
              isAmountUnknown
              isSynthetic
              readOnlyNotice
            }
          }
          previewActivity(limit: 20, offset: 0, sortOrder: "newest_first", scenario: "sample_timeline") {
            scenario
            sortOrder
            timelineStateKind
            foundationStatus
            statusLabel
            stateBadge
            stateExplanation
            accessibleStateCopy
            totalCount
            limit
            offset
            hasMore
            datedCount
            unknownDateCount
            isSynthetic
            isReadOnlyPreview
            readOnlyNotice
            items {
              id
              syntheticId
              sampleBadge
              actionKind
              actionKindLabel
              label
              detail
              fixtureTimestamp
              timestampDisplay
              isTimestampUnknown
              dateStatusLabel
              currency
              amountPaise
              monetaryLabel
              isAmountUnknown
              provenanceLabel
              boundaryNotice
              accessibleSummary
              isSynthetic
              isNonTransactional
            }
          }
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class ThrowingPreviewActivityRead : IPreviewActivityRead
    {
        public PreviewValidationResult<PreviewActivityPage> GetPreviewActivity(
            int? limit = null,
            int? offset = null,
            string? sortOrder = null,
            string? scenario = null) =>
            throw new InvalidOperationException(Sentinel);
    }

    private (HttpClient Client, Uri BaseAddress, WebApplicationFactory<Program> Factory) CreateLoopbackClient(
        IPreviewActivityRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewActivityRead));
                        if (descriptor is not null) services.Remove(descriptor);
                        services.AddSingleton(overrideService);
                    });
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
        Assert.DoesNotContain("InvalidOperationException", rawBody, StringComparison.OrdinalIgnoreCase);
        return (response.StatusCode, rawBody, JsonDocument.Parse(rawBody));
    }

    private static string FindContractPath()
    {
        var candidate = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_QUERY_CONTRACT.json");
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

    [Fact]
    public async Task Loopback_PreviewActivity_DefaultQuery_SortsNewestFirstAndPlacesUnknownDateLast()
    {
        var (client, _, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(client, PreviewActivityQuery);
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var page = doc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal("sample_timeline", page.GetProperty("scenario").GetString());
            Assert.Equal("newest_first", page.GetProperty("sortOrder").GetString());
            Assert.Equal("sample_events", page.GetProperty("timelineStateKind").GetString());
            Assert.Equal("stale", page.GetProperty("foundationStatus").GetString());
            Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(20, page.GetProperty("limit").GetInt32());
            Assert.Equal(0, page.GetProperty("offset").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(3, page.GetProperty("datedCount").GetInt32());
            Assert.Equal(1, page.GetProperty("unknownDateCount").GetInt32());
            Assert.True(page.GetProperty("isSynthetic").GetBoolean());
            Assert.True(page.GetProperty("isReadOnlyPreview").GetBoolean());

            var items = page.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(4, items.Count);
            Assert.Equal(
                [
                    "activity-sample-source-loaded",
                    "activity-sample-draft-edit",
                    "activity-sample-source-settled-zero",
                    "activity-sample-missing-date"
                ],
                items.Select(i => i.GetProperty("id").GetString()!).ToArray());

            // Verify explicit settled-zero is preserved as string "0", while missing amount is null.
            var settled = items[2];
            Assert.Equal(JsonValueKind.String, settled.GetProperty("amountPaise").ValueKind);
            Assert.Equal("0", settled.GetProperty("amountPaise").GetString());
            Assert.False(settled.GetProperty("isAmountUnknown").GetBoolean());
            Assert.Equal("Sample amount: ₹0.00", settled.GetProperty("monetaryLabel").GetString());

            var missing = items[3];
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("fixtureTimestamp").ValueKind);
            Assert.True(missing.GetProperty("isTimestampUnknown").GetBoolean());
            Assert.Equal("Not available", missing.GetProperty("timestampDisplay").GetString());
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("amountPaise").ValueKind);
            Assert.True(missing.GetProperty("isAmountUnknown").GetBoolean());
            Assert.Equal("Sample amount: Not available", missing.GetProperty("monetaryLabel").GetString());

            foreach (var item in items)
            {
                Assert.Equal("Sample", item.GetProperty("sampleBadge").GetString());
                Assert.StartsWith("sample-ref:", item.GetProperty("syntheticId").GetString()!, StringComparison.Ordinal);
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                Assert.True(item.GetProperty("isSynthetic").GetBoolean());
                Assert.True(item.GetProperty("isNonTransactional").GetBoolean());
                Assert.Contains("Sample", item.GetProperty("label").GetString()!, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public async Task Loopback_PreviewActivity_OldestFirstAndPagination_KeepUnknownTimestampLast()
    {
        var (client, _, _) = CreateLoopbackClient();

        var (_, _, oldestDoc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { sortOrder = "oldest_first" });
        using (oldestDoc)
        {
            Assert.False(oldestDoc.RootElement.TryGetProperty("errors", out _));
            var page = oldestDoc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal("oldest_first", page.GetProperty("sortOrder").GetString());
            var ids = page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetString()!).ToArray();
            Assert.Equal(
                [
                    "activity-sample-source-settled-zero",
                    "activity-sample-draft-edit",
                    "activity-sample-source-loaded",
                    "activity-sample-missing-date"
                ],
                ids);
        }

        var (_, _, page1Doc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { limit = 2, offset = 0, sortOrder = "newest_first" });
        using (page1Doc)
        {
            var page = page1Doc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(2, page.GetProperty("limit").GetInt32());
            Assert.Equal(0, page.GetProperty("offset").GetInt32());
            Assert.True(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(
                ["activity-sample-source-loaded", "activity-sample-draft-edit"],
                page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetString()!).ToArray());
        }

        var (_, _, page2Doc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { limit = 2, offset = 2, sortOrder = "newest_first" });
        using (page2Doc)
        {
            var page = page2Doc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(
                ["activity-sample-source-settled-zero", "activity-sample-missing-date"],
                page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetString()!).ToArray());
        }

        var (_, _, pastEndDoc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { limit = 5, offset = 10 });
        using (pastEndDoc)
        {
            var page = pastEndDoc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Empty(page.GetProperty("items").EnumerateArray());
        }
    }

    [Fact]
    public async Task Loopback_PreviewActivity_MissingDatesAndSampleEmptyScenarios_PreserveNullUnknowns()
    {
        var (client, _, _) = CreateLoopbackClient();

        var (_, _, missingDoc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { scenario = "missing_dates" });
        using (missingDoc)
        {
            Assert.False(missingDoc.RootElement.TryGetProperty("errors", out _));
            var page = missingDoc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal("missing_dates", page.GetProperty("scenario").GetString());
            Assert.Equal("unknown_dates", page.GetProperty("timelineStateKind").GetString());
            Assert.Equal("unavailable", page.GetProperty("foundationStatus").GetString());
            Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(0, page.GetProperty("datedCount").GetInt32());
            Assert.Equal(3, page.GetProperty("unknownDateCount").GetInt32());

            foreach (var item in page.GetProperty("items").EnumerateArray())
            {
                Assert.Equal(JsonValueKind.Null, item.GetProperty("fixtureTimestamp").ValueKind);
                Assert.True(item.GetProperty("isTimestampUnknown").GetBoolean());
                Assert.Equal("Not available", item.GetProperty("timestampDisplay").GetString());
            }
        }

        var (_, _, emptyDoc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { scenario = "sample_empty" });
        using (emptyDoc)
        {
            Assert.False(emptyDoc.RootElement.TryGetProperty("errors", out _));
            var page = emptyDoc.RootElement.GetProperty("data").GetProperty("previewActivity");
            Assert.Equal("sample_empty", page.GetProperty("scenario").GetString());
            Assert.Equal("sample_empty", page.GetProperty("timelineStateKind").GetString());
            Assert.Equal("empty", page.GetProperty("foundationStatus").GetString());
            Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(0, page.GetProperty("datedCount").GetInt32());
            Assert.Equal(0, page.GetProperty("unknownDateCount").GetInt32());
            Assert.Empty(page.GetProperty("items").EnumerateArray());
        }
    }

    [Theory]
    [InlineData(0, 0, "newest_first", "sample_timeline", "INVALID_LIMIT")]
    [InlineData(-5, 0, "newest_first", "sample_timeline", "INVALID_LIMIT")]
    [InlineData(51, 0, "newest_first", "sample_timeline", "INVALID_LIMIT")]
    [InlineData(20, -1, "newest_first", "sample_timeline", "INVALID_OFFSET")]
    [InlineData(20, 1001, "newest_first", "sample_timeline", "INVALID_OFFSET")]
    [InlineData(20, 0, "random_order", "sample_timeline", "INVALID_SORT_ORDER")]
    [InlineData(20, 0, "", "sample_timeline", "INVALID_SORT_ORDER")]
    [InlineData(20, 0, "newest_first", "live_transactions", "INVALID_SCENARIO")]
    [InlineData(20, 0, "newest_first", "", "INVALID_SCENARIO")]
    public async Task Loopback_PreviewActivity_InvalidArguments_FailClosedWithClientSafeValidationErrors(
        int limit,
        int offset,
        string sortOrder,
        string scenario,
        string expectedCode)
    {
        var (client, _, _) = CreateLoopbackClient();

        var (_, _, doc) = await PostGraphQLAsync(
            client,
            PreviewActivityQuery,
            new { limit, offset, sortOrder, scenario });
        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            var message = error.GetProperty("message").GetString();
            Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(message));
            Assert.Equal(expectedCode, error.GetProperty("extensions").GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task Loopback_PreviewActivity_AllowlistsRawKeysAndRedactsPrivateAndAccountTokens()
    {
        var rawScenarios = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
        {
            ["sample_timeline"] =
            [
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "acct_9876543210",
                    ["actionKind"] = "draft_updated",
                    ["label"] = "Draft for alice.private@example.com PAN ABCDE1234F",
                    ["detail"] = "Call 9876543210 Aadhaar 1234 5678 9012 token=supersecret123 account_number=555566667777",
                    ["fixtureTimestamp"] = "2026-10-16T08:00:00.000Z",
                    ["amountPaise"] = "250000",
                    ["sourceProvenance"] = "Contact upi_id=alice@upi for preview",
                    ["isSample"] = true,
                    // Unrecognized private keys that MUST be dropped at the boundary:
                    ["accountNumber"] = "DROP_ME_ACCOUNT_99887766",
                    ["rawSecretNote"] = "DROP_ME_SECRET_PAYLOAD",
                    ["bankCustomerId"] = "DROP_ME_CUSTOMER_42"
                }
            ]
        };

        var customRepo = SyntheticPreviewActivityRead.CreateFromRawScenarios(rawScenarios);
        var (client, _, _) = CreateLoopbackClient(overrideService: customRepo);

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(client, PreviewActivityQuery);
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            // None of the dropped private keys or raw PII values may appear anywhere in the HTTP body.
            string[] forbiddenLeakValues =
            [
                "acct_9876543210",
                "alice.private@example.com",
                "ABCDE1234F",
                "9876543210",
                "1234 5678 9012",
                "supersecret123",
                "555566667777",
                "alice@upi",
                "DROP_ME_ACCOUNT_99887766",
                "DROP_ME_SECRET_PAYLOAD",
                "DROP_ME_CUSTOMER_42"
            ];
            foreach (var leak in forbiddenLeakValues)
            {
                Assert.DoesNotContain(leak, rawBody, StringComparison.OrdinalIgnoreCase);
            }

            var item = Assert.Single(doc.RootElement.GetProperty("data").GetProperty("previewActivity").GetProperty("items").EnumerateArray());
            Assert.StartsWith("sample-item-", item.GetProperty("id").GetString()!, StringComparison.Ordinal);
            Assert.StartsWith("sample-ref:sample-item-", item.GetProperty("syntheticId").GetString()!, StringComparison.Ordinal);
            Assert.Contains(PreviewContractConstants.RedactionPlaceholder, item.GetProperty("label").GetString()!, StringComparison.Ordinal);
            Assert.Contains(PreviewContractConstants.RedactionPlaceholder, item.GetProperty("detail").GetString()!, StringComparison.Ordinal);
            Assert.Contains(PreviewContractConstants.RedactionPlaceholder, item.GetProperty("provenanceLabel").GetString()!, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("HDFC loan draft preview")]
    [InlineData("SBI synthetic fixture")]
    [InlineData("Bearer xyz12345 preview")]
    [InlineData("jwt_token fixture text")]
    public void SyntheticPreviewActivityRead_RejectsForbiddenBankBrandsAndCredentialTokens(string forbiddenText)
    {
        var rawScenarios = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
        {
            ["sample_timeline"] =
            [
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-neutrality-check",
                    ["actionKind"] = "draft_created",
                    ["label"] = forbiddenText,
                    ["detail"] = "Synthetic preview detail",
                    ["fixtureTimestamp"] = "2026-10-16T08:00:00.000Z",
                    ["amountPaise"] = "100000",
                    ["sourceProvenance"] = "Local draft preview",
                    ["isSample"] = true
                }
            ]
        };

        Assert.Throws<ArgumentException>(() => SyntheticPreviewActivityRead.CreateFromRawScenarios(rawScenarios));
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Loopback_PreviewActivity_ServiceException_IsRedactedWithoutLeakingSentinel(string environmentName)
    {
        var (client, _, _) = CreateLoopbackClient(
            overrideService: new ThrowingPreviewActivityRead(),
            environmentName: environmentName);

        var (_, rawBody, doc) = await PostGraphQLAsync(client, PreviewActivityQuery);
        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            Assert.DoesNotContain(Sentinel, rawBody, StringComparison.Ordinal);
            Assert.DoesNotContain("InvalidOperationException", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task CrossClientContractParity_SchemaAndAllFiveLoopbackQueries_MatchPreviewQueryContractJson()
    {
        var contractPath = FindContractPath();
        using var contractDoc = JsonDocument.Parse(await File.ReadAllTextAsync(contractPath));
        var contract = contractDoc.RootElement;

        var (client, _, factory) = CreateLoopbackClient();

        // 1. Verify live Hot Chocolate schema matches EVERY type, field, and nullability in PREVIEW_QUERY_CONTRACT.json.
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        Assert.Null(schema.MutationType);
        Assert.Null(schema.SubscriptionType);

        var contractTypes = contract.GetProperty("graphqlTypes").EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
        var liveObjectTypes = schema.Types
            .OfType<IObjectType>()
            .Where(t => !t.Name.StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(t => t.Name, StringComparer.Ordinal);

        foreach (var typeName in contractTypes.Keys)
        {
            Assert.Contains(typeName, liveObjectTypes.Keys);
        }

        var forbiddenTokens = contract
            .GetProperty("schemaBoundaryEvolution")
            .GetProperty("preservedInvariants")
            .GetProperty("forbiddenSurfaceTokens")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();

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
                }
            }
            else
            {
                Assert.Equal(
                    expectedFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                    liveFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
            }

            foreach (var (fieldName, expectedTypeString) in expectedFields)
            {
                Assert.Equal(expectedTypeString, liveFields[fieldName]);
                foreach (var token in forbiddenTokens)
                {
                    Assert.False(
                        fieldName.Contains(token, StringComparison.OrdinalIgnoreCase),
                        $"Contract parity failed: forbidden token '{token}' found in {typeName}.{fieldName}");
                }
            }
        }

        // 2. Exercise all five queries over real numeric-loopback HTTP and verify wire format, nullability, provenance, and redaction.
        var paiseRegex = new Regex(
            contract.GetProperty("wireEncoding").GetProperty("moneyPaise").GetProperty("pattern").GetString()!,
            RegexOptions.CultureInvariant);
        var calendarDateRegex = new Regex(
            contract.GetProperty("wireEncoding").GetProperty("datesAndTimestamps").GetProperty("calendarDate").GetProperty("pattern").GetString()!,
            RegexOptions.CultureInvariant);
        var allowedPreviewOverviewSources = contract
            .GetProperty("syntheticProvenanceAndNeutrality")
            .GetProperty("previewAllowedOverviewSources")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        var allowedProvenanceStatuses = contract
            .GetProperty("syntheticProvenanceAndNeutrality")
            .GetProperty("requiredPreviewProvenanceInvariants")
            .GetProperty("provenanceStatusValues")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        var expectedVerificationStatus = contract
            .GetProperty("syntheticProvenanceAndNeutrality")
            .GetProperty("requiredPreviewProvenanceInvariants")
            .GetProperty("verificationStatus")
            .GetString()!;
        var allowedActionKinds = contract
            .GetProperty("queries")
            .GetProperty("previewActivity")
            .GetProperty("allowedActionKinds")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToHashSet(StringComparer.Ordinal);

        var (statusCode, rawBody, responseDoc) = await PostGraphQLAsync(
            client,
            AllFiveQueriesDocument,
            new { knownId = "fixture-housing-loan", unknownId = "fixture-does-not-exist" });
        using (responseDoc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(responseDoc.RootElement.TryGetProperty("errors", out _));

            // Provider neutrality and credential redaction check on entire raw HTTP payload.
            Assert.True(PreviewQueryValidation.IsProviderNeutral(rawBody));

            var data = responseDoc.RootElement.GetProperty("data");

            // overview
            var overview = data.GetProperty("overview");
            Assert.Equal("INR", overview.GetProperty("currency").GetString());
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
            Assert.Equal("unavailable", overview.GetProperty("source").GetString());
            Assert.Contains(overview.GetProperty("source").GetString()!, allowedPreviewOverviewSources);

            // previewSources
            var sourcesPage = data.GetProperty("previewSources");
            Assert.True(sourcesPage.GetProperty("isSynthetic").GetBoolean());
            Assert.True(sourcesPage.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.False(sourcesPage.GetProperty("countInferred").GetBoolean());
            var sourceItems = sourcesPage.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(6, sourceItems.Count);
            foreach (var item in sourceItems)
            {
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                AssertPaiseOrNull(item.GetProperty("outstandingPaise"), paiseRegex);
                AssertPaiseOrNull(item.GetProperty("minimumDuePaise"), paiseRegex);
                AssertCalendarDateOrNull(item.GetProperty("asOfDate"), calendarDateRegex);
                Assert.True(item.GetProperty("isSynthetic").GetBoolean());
                Assert.False(item.GetProperty("isVerifiedSource").GetBoolean());
                Assert.Equal(expectedVerificationStatus, item.GetProperty("verificationStatus").GetString());
                Assert.Contains(item.GetProperty("provenanceStatus").GetString()!, allowedProvenanceStatuses);
            }

            // previewSourceById (found + unknown valid ID)
            var knownSource = data.GetProperty("knownSource");
            Assert.True(knownSource.GetProperty("isSynthetic").GetBoolean());
            Assert.True(knownSource.GetProperty("isReadOnlyPreview").GetBoolean());
            var provenance = knownSource.GetProperty("provenance");
            Assert.False(provenance.GetProperty("isVerifiedSource").GetBoolean());
            Assert.Equal(expectedVerificationStatus, provenance.GetProperty("verificationStatus").GetString());
            Assert.Contains(provenance.GetProperty("provenanceStatus").GetString()!, allowedProvenanceStatuses);
            var amountOverview = provenance.GetProperty("amountOverview");
            Assert.Equal("INR", amountOverview.GetProperty("currency").GetString());
            AssertPaiseOrNull(amountOverview.GetProperty("totalOutstandingPaise"), paiseRegex);
            Assert.Contains(amountOverview.GetProperty("source").GetString()!, allowedPreviewOverviewSources);
            Assert.NotEqual("verified_source", amountOverview.GetProperty("source").GetString());
            Assert.Equal(JsonValueKind.Null, data.GetProperty("unknownSource").ValueKind);

            // previewUpcomingDue
            var upcoming = data.GetProperty("previewUpcomingDue");
            Assert.True(upcoming.GetProperty("isPreviewMode").GetBoolean());
            Assert.True(upcoming.GetProperty("isSynthetic").GetBoolean());
            Assert.True(upcoming.GetProperty("isReadOnlyPreview").GetBoolean());
            AssertCalendarDateOrNull(upcoming.GetProperty("referenceDate"), calendarDateRegex);
            var upcomingItems = upcoming.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(3, upcomingItems.Count);
            foreach (var item in upcomingItems)
            {
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                AssertCalendarDateOrNull(item.GetProperty("dueDate"), calendarDateRegex);
                AssertPaiseOrNull(item.GetProperty("amountPaise"), paiseRegex);
                Assert.True(item.GetProperty("isSynthetic").GetBoolean());
            }

            // previewActivity
            var activity = data.GetProperty("previewActivity");
            Assert.True(activity.GetProperty("isSynthetic").GetBoolean());
            Assert.True(activity.GetProperty("isReadOnlyPreview").GetBoolean());
            var activityItems = activity.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(4, activityItems.Count);
            foreach (var item in activityItems)
            {
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                Assert.Contains(item.GetProperty("actionKind").GetString()!, allowedActionKinds);
                AssertPaiseOrNull(item.GetProperty("amountPaise"), paiseRegex);
                AssertTimestampOrNull(item.GetProperty("fixtureTimestamp"));
                Assert.StartsWith("sample-ref:", item.GetProperty("syntheticId").GetString()!, StringComparison.Ordinal);
                Assert.True(item.GetProperty("isSynthetic").GetBoolean());
                Assert.True(item.GetProperty("isNonTransactional").GetBoolean());
            }
        }
    }

    private static void AssertPaiseOrNull(JsonElement element, Regex paiseRegex)
    {
        if (element.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        Assert.Equal(JsonValueKind.String, element.ValueKind);
        Assert.Matches(paiseRegex, element.GetString()!);
    }

    private static void AssertCalendarDateOrNull(JsonElement element, Regex dateRegex)
    {
        if (element.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        Assert.Equal(JsonValueKind.String, element.ValueKind);
        var raw = element.GetString()!;
        Assert.Matches(dateRegex, raw);
        Assert.NotNull(PreviewQueryValidation.TryParseSafeCalendarDate(raw));
    }

    private static void AssertTimestampOrNull(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        Assert.Equal(JsonValueKind.String, element.ValueKind);
        Assert.True(DateTimeOffset.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
