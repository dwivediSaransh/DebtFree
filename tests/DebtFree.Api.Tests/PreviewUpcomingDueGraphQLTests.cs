using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using DebtFree.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewUpcomingDueGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_UPCOMING_DUE_SENTINEL";

    private const string PreviewUpcomingDueQuery = """
        query PreviewUpcomingDue($limit: Int, $referenceDate: String, $scenario: String) {
          previewUpcomingDue(limit: $limit, referenceDate: $referenceDate, scenario: $scenario) {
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
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class ThrowingPreviewUpcomingDueRead : IPreviewUpcomingDueRead
    {
        public PreviewValidationResult<PreviewUpcomingDueResult> GetPreviewUpcomingDue(
            int? limit = null,
            string? referenceDate = null,
            string? scenario = null) =>
            throw new InvalidOperationException(Sentinel);
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewUpcomingDueRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewUpcomingDueRead));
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
        return (client, uri);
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

    [Fact]
    public async Task Loopback_PreviewUpcomingDue_DefaultQuery_ServesSampleListAndPreservesOverview()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(client, """
            query {
              overview { currency totalOutstandingPaise asOf source }
              previewUpcomingDue {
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
            }
            """);

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var data = doc.RootElement.GetProperty("data");
            var overview = data.GetProperty("overview");
            Assert.Equal("INR", overview.GetProperty("currency").GetString());
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
            Assert.Equal("unavailable", overview.GetProperty("source").GetString());

            var result = data.GetProperty("previewUpcomingDue");
            Assert.True(result.GetProperty("isPreviewMode").GetBoolean());
            Assert.Equal("sample_list", result.GetProperty("scenario").GetString());
            Assert.Equal("sample_scheduled", result.GetProperty("dueStateKind").GetString());
            Assert.Equal("stale", result.GetProperty("foundationStatus").GetString());
            Assert.Equal("2026-11-18", result.GetProperty("referenceDate").GetString());
            Assert.Equal("18 Nov 2026", result.GetProperty("referenceDateDisplay").GetString());
            Assert.Equal(3, result.GetProperty("totalCount").GetInt32());
            Assert.False(result.GetProperty("hasMore").GetBoolean());
            Assert.Equal(2, result.GetProperty("knownDateCount").GetInt32());
            Assert.Equal(1, result.GetProperty("unknownCount").GetInt32());
            Assert.Equal(0, result.GetProperty("overdueCount").GetInt32());
            Assert.True(result.GetProperty("isSynthetic").GetBoolean());
            Assert.True(result.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Contains("No repayment recommendation", result.GetProperty("actionsUnavailableNotice").GetString());
            Assert.DoesNotContain("snowball", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("avalanche", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.True(PreviewQueryValidation.IsProviderNeutral(rawBody));

            var items = result.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(3, items.Count);

            var housing = items[0];
            Assert.Equal("upcoming-housing-sample", housing.GetProperty("id").GetString());
            Assert.StartsWith("Sample · ", housing.GetProperty("label").GetString()!);
            Assert.Equal("INR", housing.GetProperty("currency").GetString());
            Assert.Equal("2026-12-05", housing.GetProperty("dueDate").GetString());
            Assert.Equal("05 Dec 2026", housing.GetProperty("dueDateDisplay").GetString());
            Assert.False(housing.GetProperty("isDateUnknown").GetBoolean());
            Assert.Equal("upcoming", housing.GetProperty("temporalStatus").GetString());
            Assert.False(housing.GetProperty("isOverdue").GetBoolean());
            Assert.Equal(-17, housing.GetProperty("daysPastReference").GetInt32());
            Assert.Equal("2200000", housing.GetProperty("amountPaise").GetString());
            Assert.Equal("₹22,000.00", housing.GetProperty("amountDisplay").GetString());
            Assert.False(housing.GetProperty("isAmountUnknown").GetBoolean());
            Assert.True(housing.GetProperty("isSynthetic").GetBoolean());

            var unscheduled = items[2];
            Assert.Equal("upcoming-unscheduled-sample", unscheduled.GetProperty("id").GetString());
            Assert.Equal(JsonValueKind.Null, unscheduled.GetProperty("dueDate").ValueKind);
            Assert.Equal("Not available", unscheduled.GetProperty("dueDateDisplay").GetString());
            Assert.True(unscheduled.GetProperty("isDateUnknown").GetBoolean());
            Assert.Equal("unknown", unscheduled.GetProperty("temporalStatus").GetString());
            Assert.False(unscheduled.GetProperty("isOverdue").GetBoolean());
            Assert.Equal(JsonValueKind.Null, unscheduled.GetProperty("daysPastReference").ValueKind);
            Assert.Equal(JsonValueKind.Null, unscheduled.GetProperty("amountPaise").ValueKind);
            Assert.Equal("Not available", unscheduled.GetProperty("amountDisplay").GetString());
            Assert.True(unscheduled.GetProperty("isAmountUnknown").GetBoolean());
            Assert.True(unscheduled.GetProperty("isSynthetic").GetBoolean());
        }
    }

    [Fact]
    public async Task Loopback_PreviewUpcomingDue_LimitBoundsReturnedItemsAndSetsHasMore()
    {
        var (client, _) = CreateLoopbackClient();

        using (var first = (await PostGraphQLAsync(client, PreviewUpcomingDueQuery, new { limit = 1, scenario = "sample_list" })).Document)
        {
            var result = first.RootElement.GetProperty("data").GetProperty("previewUpcomingDue");
            Assert.Equal(3, result.GetProperty("totalCount").GetInt32());
            Assert.True(result.GetProperty("hasMore").GetBoolean());
            var item = Assert.Single(result.GetProperty("items").EnumerateArray());
            Assert.Equal("upcoming-housing-sample", item.GetProperty("id").GetString());
        }

        using (var exact = (await PostGraphQLAsync(client, PreviewUpcomingDueQuery, new { limit = 3, scenario = "sample_list" })).Document)
        {
            var result = exact.RootElement.GetProperty("data").GetProperty("previewUpcomingDue");
            Assert.Equal(3, result.GetProperty("totalCount").GetInt32());
            Assert.False(result.GetProperty("hasMore").GetBoolean());
            Assert.Equal(3, result.GetProperty("items").GetArrayLength());
        }
    }

    [Fact]
    public async Task Loopback_PreviewUpcomingDue_SampleEmptyScenario_ReturnsExplicitEmptyWithoutFalseClearance()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            PreviewUpcomingDueQuery,
            new { limit = 10, referenceDate = "2026-11-18", scenario = "sample_empty" });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var result = doc.RootElement.GetProperty("data").GetProperty("previewUpcomingDue");
            Assert.True(result.GetProperty("isPreviewMode").GetBoolean());
            Assert.Equal("sample_empty", result.GetProperty("scenario").GetString());
            Assert.Equal("sample_empty", result.GetProperty("dueStateKind").GetString());
            Assert.Equal("empty", result.GetProperty("foundationStatus").GetString());
            Assert.Equal(0, result.GetProperty("totalCount").GetInt32());
            Assert.False(result.GetProperty("hasMore").GetBoolean());
            Assert.Equal(0, result.GetProperty("knownDateCount").GetInt32());
            Assert.Equal(0, result.GetProperty("unknownCount").GetInt32());
            Assert.Equal(0, result.GetProperty("overdueCount").GetInt32());
            Assert.Empty(result.GetProperty("items").EnumerateArray());
            Assert.True(result.GetProperty("isSynthetic").GetBoolean());
            Assert.True(result.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Contains("not connected account status", result.GetProperty("stateExplanation").GetString(), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("missing_only", 3, 1, 3)]
    [InlineData("invalid_fallback", 2, 1, 2)]
    public async Task Loopback_PreviewUpcomingDue_MissingAndInvalidScenarios_PreserveNullDatesAndAmountsNeverZero(
        string scenario,
        int expectedTotal,
        int expectedKnownDates,
        int expectedUnknownCount)
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            PreviewUpcomingDueQuery,
            new { limit = 20, referenceDate = "2026-11-18", scenario });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var result = doc.RootElement.GetProperty("data").GetProperty("previewUpcomingDue");
            Assert.Equal(scenario, result.GetProperty("scenario").GetString());
            Assert.Equal("unknown_due_dates", result.GetProperty("dueStateKind").GetString());
            Assert.Equal("unavailable", result.GetProperty("foundationStatus").GetString());
            Assert.Equal(expectedTotal, result.GetProperty("totalCount").GetInt32());
            Assert.Equal(expectedKnownDates, result.GetProperty("knownDateCount").GetInt32());
            Assert.Equal(expectedUnknownCount, result.GetProperty("unknownCount").GetInt32());
            Assert.Equal(0, result.GetProperty("overdueCount").GetInt32());

            foreach (var item in result.GetProperty("items").EnumerateArray())
            {
                if (item.GetProperty("isDateUnknown").GetBoolean())
                {
                    Assert.Equal(JsonValueKind.Null, item.GetProperty("dueDate").ValueKind);
                    Assert.Equal("Not available", item.GetProperty("dueDateDisplay").GetString());
                    Assert.Equal("unknown", item.GetProperty("temporalStatus").GetString());
                    Assert.False(item.GetProperty("isOverdue").GetBoolean());
                    Assert.Equal(JsonValueKind.Null, item.GetProperty("daysPastReference").ValueKind);
                }

                if (item.GetProperty("isAmountUnknown").GetBoolean())
                {
                    Assert.Equal(JsonValueKind.Null, item.GetProperty("amountPaise").ValueKind);
                    Assert.Equal("Not available", item.GetProperty("amountDisplay").GetString());
                }
                else
                {
                    Assert.NotEqual("0", item.GetProperty("amountPaise").GetString());
                }
            }
        }
    }

    [Fact]
    public async Task Loopback_PreviewUpcomingDue_OverdueBoundaryScenario_EvaluatesReferenceDateDeterministically()
    {
        var (client, _) = CreateLoopbackClient();

        using (var defaultRefDoc = (await PostGraphQLAsync(
            client,
            PreviewUpcomingDueQuery,
            new { scenario = "overdue_boundary", referenceDate = "2026-11-18" })).Document)
        {
            Assert.False(defaultRefDoc.RootElement.TryGetProperty("errors", out _));
            var result = defaultRefDoc.RootElement.GetProperty("data").GetProperty("previewUpcomingDue");
            Assert.Equal("sample_overdue_boundary", result.GetProperty("dueStateKind").GetString());
            Assert.Equal("stale", result.GetProperty("foundationStatus").GetString());
            Assert.Equal("2026-11-18", result.GetProperty("referenceDate").GetString());
            Assert.Equal("18 Nov 2026", result.GetProperty("referenceDateDisplay").GetString());
            Assert.Equal(6, result.GetProperty("totalCount").GetInt32());
            Assert.Equal(4, result.GetProperty("knownDateCount").GetInt32());
            Assert.Equal(2, result.GetProperty("unknownCount").GetInt32());
            Assert.Equal(2, result.GetProperty("overdueCount").GetInt32());

            var items = result.GetProperty("items").EnumerateArray()
                .ToDictionary(i => i.GetProperty("id").GetString()!, StringComparer.Ordinal);

            Assert.Equal("past_due", items["overdue-past-sample"].GetProperty("temporalStatus").GetString());
            Assert.True(items["overdue-past-sample"].GetProperty("isOverdue").GetBoolean());
            Assert.Equal(8, items["overdue-past-sample"].GetProperty("daysPastReference").GetInt32());

            Assert.Equal("past_due", items["overdue-yesterday-boundary-sample"].GetProperty("temporalStatus").GetString());
            Assert.True(items["overdue-yesterday-boundary-sample"].GetProperty("isOverdue").GetBoolean());
            Assert.Equal(1, items["overdue-yesterday-boundary-sample"].GetProperty("daysPastReference").GetInt32());

            Assert.Equal("due_on_reference_date", items["boundary-due-today-sample"].GetProperty("temporalStatus").GetString());
            Assert.False(items["boundary-due-today-sample"].GetProperty("isOverdue").GetBoolean());
            Assert.Equal(0, items["boundary-due-today-sample"].GetProperty("daysPastReference").GetInt32());

            Assert.Equal("upcoming", items["boundary-upcoming-sample"].GetProperty("temporalStatus").GetString());
            Assert.False(items["boundary-upcoming-sample"].GetProperty("isOverdue").GetBoolean());
            Assert.Equal(-1, items["boundary-upcoming-sample"].GetProperty("daysPastReference").GetInt32());

            Assert.Equal("unknown", items["boundary-unknown-date-sample"].GetProperty("temporalStatus").GetString());
            Assert.False(items["boundary-unknown-date-sample"].GetProperty("isOverdue").GetBoolean());
            Assert.Equal(JsonValueKind.Null, items["boundary-unknown-date-sample"].GetProperty("daysPastReference").ValueKind);

            Assert.Equal("unknown", items["boundary-invalid-date-sample"].GetProperty("temporalStatus").GetString());
            Assert.False(items["boundary-invalid-date-sample"].GetProperty("isOverdue").GetBoolean());
            Assert.Equal(JsonValueKind.Null, items["boundary-invalid-date-sample"].GetProperty("dueDate").ValueKind);
        }

        using (var shiftedRefDoc = (await PostGraphQLAsync(
            client,
            PreviewUpcomingDueQuery,
            new { scenario = "overdue_boundary", referenceDate = "2026-11-20" })).Document)
        {
            Assert.False(shiftedRefDoc.RootElement.TryGetProperty("errors", out _));
            var result = shiftedRefDoc.RootElement.GetProperty("data").GetProperty("previewUpcomingDue");
            Assert.Equal("2026-11-20", result.GetProperty("referenceDate").GetString());
            Assert.Equal("20 Nov 2026", result.GetProperty("referenceDateDisplay").GetString());
            Assert.Equal(4, result.GetProperty("overdueCount").GetInt32());
        }
    }

    [Theory]
    [InlineData(0, "2026-11-18", "sample_list", "INVALID_LIMIT", "limit")]
    [InlineData(-1, "2026-11-18", "sample_list", "INVALID_LIMIT", "limit")]
    [InlineData(51, "2026-11-18", "sample_list", "INVALID_LIMIT", "limit")]
    [InlineData(10, "", "sample_list", "INVALID_REFERENCE_DATE", "referenceDate")]
    [InlineData(10, "2026-02-30", "sample_list", "INVALID_REFERENCE_DATE", "referenceDate")]
    [InlineData(10, "2026/11/18", "sample_list", "INVALID_REFERENCE_DATE", "referenceDate")]
    [InlineData(10, "1899-12-31", "sample_list", "INVALID_REFERENCE_DATE", "referenceDate")]
    [InlineData(10, "2101-01-01", "sample_list", "INVALID_REFERENCE_DATE", "referenceDate")]
    [InlineData(10, "2026-11-18", "", "INVALID_SCENARIO", "scenario")]
    [InlineData(10, "2026-11-18", "live_payments", "INVALID_SCENARIO", "scenario")]
    [InlineData(10, "2026-11-18", "snowball_plan", "INVALID_SCENARIO", "scenario")]
    public async Task Loopback_PreviewUpcomingDue_InvalidArguments_FailClosedWithClientSafeError(
        int limit,
        string referenceDate,
        string scenario,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();

        var (_, rawBody, doc) = await PostGraphQLAsync(
            client,
            PreviewUpcomingDueQuery,
            new { limit, referenceDate, scenario });

        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var firstError = Assert.Single(errors.EnumerateArray());
            var message = firstError.GetProperty("message").GetString()!;
            var extensions = firstError.GetProperty("extensions");
            Assert.Equal(expectedCode, extensions.GetProperty("code").GetString());
            Assert.Equal(expectedField, extensions.GetProperty("field").GetString());
            Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(message));
            Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("data").ValueKind);
            Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(scenario) && expectedField == "scenario")
            {
                Assert.DoesNotContain(scenario, message, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Loopback_ServiceFailure_RedactsSentinelAndExceptionDetails(string environment)
    {
        var (client, _) = CreateLoopbackClient(new ThrowingPreviewUpcomingDueRead(), environment);

        var (_, rawBody, doc) = await PostGraphQLAsync(
            client,
            PreviewUpcomingDueQuery,
            new { limit = 5, referenceDate = "2026-11-18", scenario = "sample_list" });

        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            Assert.DoesNotContain(Sentinel, rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("InvalidOperationException", rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Loopback_PrivatePatternsInFixtureText_AreRedactedAndBankBrandsRejected()
    {
        var repoWithPrivateText = SyntheticPreviewUpcomingDueRead.CreateFromScenarios(
            new Dictionary<string, IReadOnlyList<SyntheticPreviewUpcomingDueSeed>>(StringComparer.Ordinal)
            {
                ["sample_list"] =
                [
                    new SyntheticPreviewUpcomingDueSeed(
                        Id: "upcoming-redacted-sample",
                        Label: "Simulated Entry contact@example.com phone +91 9876543210",
                        Category: "PAN ABCDE1234F",
                        Currency: "INR",
                        DueDate: "2026-12-01",
                        AmountPaise: "1000000000")
                ]
            });

        var (client, _) = CreateLoopbackClient(repoWithPrivateText);
        var (_, rawBody, doc) = await PostGraphQLAsync(client, PreviewUpcomingDueQuery, new { scenario = "sample_list" });
        using (doc)
        {
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            Assert.DoesNotContain("contact@example.com", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("9876543210", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ABCDE1234F", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(PreviewContractConstants.RedactionPlaceholder, rawBody);
            var item = Assert.Single(doc.RootElement.GetProperty("data").GetProperty("previewUpcomingDue").GetProperty("items").EnumerateArray());
            Assert.Equal("₹1,00,00,000.00", item.GetProperty("amountDisplay").GetString());
        }

        Assert.Throws<ArgumentException>(() => SyntheticPreviewUpcomingDueRead.CreateFromScenarios(
            new Dictionary<string, IReadOnlyList<SyntheticPreviewUpcomingDueSeed>>(StringComparer.Ordinal)
            {
                ["sample_list"] =
                [
                    new SyntheticPreviewUpcomingDueSeed(
                        Id: "upcoming-bank-brand",
                        Label: "HDFC Sample EMI",
                        Category: "Loan",
                        Currency: "INR",
                        DueDate: "2026-12-01",
                        AmountPaise: "1000")
                ]
            }));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
