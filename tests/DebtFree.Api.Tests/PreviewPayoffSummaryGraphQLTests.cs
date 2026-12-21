using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using DebtFree.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewPayoffSummaryGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_PAYOFF_SUMMARY_SENTINEL";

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

    private readonly List<IDisposable> _disposables = new();

    private sealed class ThrowingPreviewPayoffSummaryRead : IPreviewPayoffSummaryRead
    {
        public PreviewValidationResult<PreviewPayoffSummaryResult> GetPreviewPayoffSummary(
            string? scenario = null,
            bool? includeDrafts = null,
            string? referenceDate = null) =>
            throw new InvalidOperationException(Sentinel);
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewPayoffSummaryRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPayoffSummaryRead));
                        if (descriptor is not null) services.Remove(descriptor);
                        services.AddSingleton(overrideService);
                    });
                }
            });

        factory.UseKestrel();
        _disposables.Add(factory);

        var client = factory.CreateClient();
        _disposables.Add(client);
        return (client, client.BaseAddress!);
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

    [Fact]
    public async Task PreviewPayoffSummary_DefaultArguments_ReturnsSyntheticAggregateWithProvenanceAndUnavailableStates()
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery);

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");

            Assert.Equal("INR", summary.GetProperty("currency").GetString());
            Assert.Equal("47000000", summary.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal("₹4,70,000.00", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(2, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(5, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal("2026-11-25", summary.GetProperty("earliestDueDate").GetString());
            Assert.Equal("25 Nov 2026", summary.GetProperty("earliestDueDateDisplay").GetString());
            Assert.False(summary.GetProperty("isEarliestDateUnknown").GetBoolean());
            Assert.Equal(0, summary.GetProperty("overdueCount").GetInt32());

            // Explicit unavailable states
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

            // Synthetic provenance invariants
            Assert.True(summary.GetProperty("isSynthetic").GetBoolean());
            Assert.True(summary.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.Equal(PreviewDraftConstants.SummaryBoundaryNotice, summary.GetProperty("boundaryNotice").GetString());
            Assert.Equal("synthetic_preview", summary.GetProperty("provenanceStatus").GetString());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_IncludeDraftsFalse_ExcludesDraftsFromTotalAndEarliestDate()
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { includeDrafts = false });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");

            Assert.Equal("INR", summary.GetProperty("currency").GetString());
            Assert.Equal("42000000", summary.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal("₹4,20,000.00", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(0, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal("2026-12-05", summary.GetProperty("earliestDueDate").GetString());
            Assert.Equal("5 Dec 2026", summary.GetProperty("earliestDueDateDisplay").GetString());
            Assert.False(summary.GetProperty("isEarliestDateUnknown").GetBoolean());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_ScenarioZeroDrafts_ReturnsSourceOnlyTotals()
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { scenario = "zero_drafts" });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");

            Assert.Equal("42000000", summary.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal("₹4,20,000.00", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(0, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal("2026-12-05", summary.GetProperty("earliestDueDate").GetString());
            Assert.Equal("5 Dec 2026", summary.GetProperty("earliestDueDateDisplay").GetString());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_ScenarioMissingAmounts_ReturnsNullTotalAndNotAvailable()
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { scenario = "missing_amounts" });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");

            Assert.Equal(JsonValueKind.Null, summary.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal("Not available", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(1, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(2, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(3, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal("2026-12-25", summary.GetProperty("earliestDueDate").GetString());
            Assert.Equal("25 Dec 2026", summary.GetProperty("earliestDueDateDisplay").GetString());
            Assert.False(summary.GetProperty("isEarliestDateUnknown").GetBoolean());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_ScenarioHighBalance_HandlesLargePaiseWithoutFloatingPointErrorOrOverflow()
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { scenario = "high_balance" });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");

            Assert.Equal("950000000000000000", summary.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal(PreviewDraftValidation.FormatPaise("950000000000000000"), summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(1, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(1, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(2, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal("2026-12-01", summary.GetProperty("earliestDueDate").GetString());
            Assert.Equal("1 Dec 2026", summary.GetProperty("earliestDueDateDisplay").GetString());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_ScenarioSampleEmpty_ReturnsZeroCountsAndNullTotals()
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { scenario = "sample_empty" });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");

            Assert.Equal(JsonValueKind.Null, summary.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal("Not available", summary.GetProperty("formattedTotalOutstanding").GetString());
            Assert.Equal(0, summary.GetProperty("totalDraftCount").GetInt32());
            Assert.Equal(0, summary.GetProperty("totalSourceCount").GetInt32());
            Assert.Equal(0, summary.GetProperty("totalCombinedCount").GetInt32());
            Assert.Equal(JsonValueKind.Null, summary.GetProperty("earliestDueDate").ValueKind);
            Assert.Equal("Not specified", summary.GetProperty("earliestDueDateDisplay").GetString());
            Assert.True(summary.GetProperty("isEarliestDateUnknown").GetBoolean());
            Assert.Equal(0, summary.GetProperty("overdueCount").GetInt32());
        }
    }

    [Theory]
    [InlineData("2026-11-18", 0)]
    [InlineData("2026-11-26", 1)]
    [InlineData("2026-12-06", 2)]
    [InlineData("2026-12-11", 3)]
    [InlineData("2026-12-16", 4)]
    [InlineData("2026-12-21", 5)]
    public async Task PreviewPayoffSummary_ReferenceDateEvaluation_ComputesOverdueCountCorrectly(string refDate, int expectedOverdue)
    {
        var (client, _) = CreateLoopbackClient();
        var (statusCode, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { referenceDate = refDate });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var summary = doc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");
            Assert.Equal(expectedOverdue, summary.GetProperty("overdueCount").GetInt32());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_InvalidScenario_FailsWithStructuredGraphQLError()
    {
        var (client, _) = CreateLoopbackClient();
        var (_, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { scenario = "unsupported_scenario" });

        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            Assert.Equal("INVALID_SCENARIO", error.GetProperty("extensions").GetProperty("code").GetString());
            Assert.Equal("scenario", error.GetProperty("extensions").GetProperty("field").GetString());
            Assert.Contains("sample_aggregate", error.GetProperty("message").GetString()!);
        }
    }

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("2026-13-01")]
    [InlineData("not-a-date")]
    [InlineData("1899-12-31")]
    [InlineData("2101-01-01")]
    [InlineData("2026/11/18")]
    public async Task PreviewPayoffSummary_InvalidReferenceDate_FailsWithStructuredGraphQLError(string invalidDate)
    {
        var (client, _) = CreateLoopbackClient();
        var (_, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery, new { referenceDate = invalidDate });

        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            Assert.Equal("INVALID_CALENDAR_DATE", error.GetProperty("extensions").GetProperty("code").GetString());
            Assert.Equal("referenceDate", error.GetProperty("extensions").GetProperty("field").GetString());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_MutationAndSubscription_AreRejected()
    {
        var (client, _) = CreateLoopbackClient();

        var (mutStatus, _, mutDoc) = await PostGraphQLAsync(client, "mutation { previewPayoffSummary { currency } }");
        using (mutDoc)
        {
            Assert.True(mutDoc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
        }

        var (subStatus, _, subDoc) = await PostGraphQLAsync(client, "subscription { previewPayoffSummary { currency } }");
        using (subDoc)
        {
            Assert.True(subDoc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
        }
    }

    [Fact]
    public async Task PreviewPayoffSummary_ThrowsInternalError_RedactsSensitiveDataAndReturnsSafeError()
    {
        var (client, _) = CreateLoopbackClient(new ThrowingPreviewPayoffSummaryRead());
        var (_, _, doc) = await PostGraphQLAsync(client, PayoffSummaryQuery);

        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var error = Assert.Single(errors.EnumerateArray());
            var message = error.GetProperty("message").GetString()!;
            Assert.DoesNotContain(Sentinel, message);
            Assert.DoesNotContain("Exception", message);
            Assert.DoesNotContain("StackTrace", message);
            Assert.DoesNotContain("C:/", message);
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
