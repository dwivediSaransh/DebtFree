using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebtFree.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class PreviewDraftGraphQLTests : IDisposable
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

    private readonly List<IDisposable> _disposables = new();

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(string? environmentName = null)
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
        Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        return (response.StatusCode, rawBody, JsonDocument.Parse(rawBody));
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_ValidDraft_ReturnsNormalizedResultAndSyntheticProvenance()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "  Personal Loan Repayment  ",
                amountPaise = "1500000",
                dueDate = "2026-12-15",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal("Personal Loan Repayment", result.GetProperty("label").GetString());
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

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.Empty(errors);
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_OmittedOptionalDueDate_RemainsUnknownAndNotOverdue()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Family Support Note",
                amountPaise = "500000",
                dueDate = (string?)null,
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("dueDate").ValueKind);
            Assert.Equal("Not specified", result.GetProperty("dueDateDisplay").GetString());
            Assert.True(result.GetProperty("isDateUnknown").GetBoolean());
            Assert.False(result.GetProperty("isOverdue").GetBoolean());
            Assert.Empty(result.GetProperty("errors").EnumerateArray());
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_OverdueDate_FlagsIsOverdue()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Older Past Due Borrowing",
                amountPaise = "250000",
                dueDate = "2026-10-15",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal("2026-10-15", result.GetProperty("dueDate").GetString());
            Assert.Equal("15 Oct 2026", result.GetProperty("dueDateDisplay").GetString());
            Assert.False(result.GetProperty("isDateUnknown").GetBoolean());
            Assert.True(result.GetProperty("isOverdue").GetBoolean());
            Assert.Empty(result.GetProperty("errors").EnumerateArray());
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_OmittedCurrency_DefaultsToINR()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            """
            query {
              validateDebtEntryDraftPreview(label: "Default Currency Draft", amountPaise: "100000") {
                isValid
                currency
                formattedAmount
                errors { code }
              }
            }
            """);

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal("INR", result.GetProperty("currency").GetString());
            Assert.Equal("₹1,000.00", result.GetProperty("formattedAmount").GetString());
            Assert.Empty(result.GetProperty("errors").EnumerateArray());
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_MaxSupportedPaise_FormatsCorrectly()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Huge Synthetic Debt",
                amountPaise = "999999999999999999",
                dueDate = "2027-01-01",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.True(result.GetProperty("isValid").GetBoolean());
            Assert.Equal("999999999999999999", result.GetProperty("amountPaise").GetString());
            Assert.Equal("₹9,99,99,99,99,99,99,999.99", result.GetProperty("formattedAmount").GetString());
            Assert.Empty(result.GetProperty("errors").EnumerateArray());
        }
    }

    [Theory]
    [InlineData("0", "zero")]
    [InlineData("-100", "negative")]
    [InlineData("15000.50", "decimal")]
    [InlineData("", "blank")]
    [InlineData("   ", "blank")]
    [InlineData("not_numeric", "invalid")]
    [InlineData("1000000000000000000", "overflow")]
    public async Task Loopback_ValidateDebtEntryDraftPreview_InvalidPaise_ReturnsStructuredErrors(
        string invalidPaise,
        string expectedErrorCode)
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Valid Creditor Name",
                amountPaise = invalidPaise,
                dueDate = "2026-12-01",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.False(result.GetProperty("isValid").GetBoolean());
            Assert.Equal(JsonValueKind.Null, result.GetProperty("amountPaise").ValueKind);
            Assert.Equal("Not available", result.GetProperty("formattedAmount").GetString());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matching = Assert.Single(errors, e => e.GetProperty("field").GetString() == "amount");
            Assert.Equal(expectedErrorCode, matching.GetProperty("code").GetString());
            Assert.False(string.IsNullOrWhiteSpace(matching.GetProperty("message").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(matching.GetProperty("accessibilityMessage").GetString()));
        }
    }

    [Theory]
    [InlineData("", "required")]
    [InlineData("   ", "required")]
    [InlineData("1234 5678 9012", "rejected_pii")]
    [InlineData("ABCDE1234F", "rejected_pii")]
    [InlineData("+91 9876543210", "rejected_pii")]
    [InlineData("creditor@sample.com", "rejected_pii")]
    [InlineData("token: secret_12345", "rejected_pii")]
    [InlineData("Bearer eyJhbGciOi...", "rejected_pii")]
    [InlineData("HDFC Bank Personal Loan", "rejected_pii")]
    [InlineData("State Bank of India Loan", "rejected_pii")]
    [InlineData("ICICI Gold Loan", "rejected_pii")]
    [InlineData("<script>alert('xss')</script>", "invalid_format")]
    [InlineData("Invalid\u0000Control", "invalid_format")]
    public async Task Loopback_ValidateDebtEntryDraftPreview_InvalidLabel_ReturnsStructuredErrors(
        string invalidLabel,
        string expectedErrorCode)
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = invalidLabel,
                amountPaise = "500000",
                dueDate = "2026-12-01",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matching = Assert.Single(errors, e => e.GetProperty("field").GetString() == "label");
            Assert.Equal(expectedErrorCode, matching.GetProperty("code").GetString());
            Assert.False(string.IsNullOrWhiteSpace(matching.GetProperty("message").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(matching.GetProperty("accessibilityMessage").GetString()));
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_LabelOverflow_ReturnsStructuredError()
    {
        var (client, _) = CreateLoopbackClient();
        var longLabel = new string('A', 101);

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = longLabel,
                amountPaise = "500000",
                dueDate = "2026-12-01",
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.False(result.GetProperty("isValid").GetBoolean());
            var matching = Assert.Single(result.GetProperty("errors").EnumerateArray(), e => e.GetProperty("field").GetString() == "label");
            Assert.Equal("overflow", matching.GetProperty("code").GetString());
        }
    }

    [Theory]
    [InlineData("2026-02-30", "invalid_date")]
    [InlineData("2025-02-29", "invalid_date")]
    [InlineData("2026/12/15", "invalid_format")]
    [InlineData("15-12-2026", "invalid_format")]
    [InlineData("1899-12-31", "invalid_date")]
    [InlineData("2101-01-01", "invalid_date")]
    public async Task Loopback_ValidateDebtEntryDraftPreview_InvalidDueDate_ReturnsStructuredErrors(
        string invalidDueDate,
        string expectedErrorCode)
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Valid Debt",
                amountPaise = "500000",
                dueDate = invalidDueDate,
                currency = "INR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matching = Assert.Single(errors, e => e.GetProperty("field").GetString() == "dueDate");
            Assert.Equal(expectedErrorCode, matching.GetProperty("code").GetString());
            Assert.False(string.IsNullOrWhiteSpace(matching.GetProperty("message").GetString()));
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_InvalidCurrency_ReturnsStructuredError()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "Foreign Debt Attempt",
                amountPaise = "500000",
                dueDate = "2026-12-01",
                currency = "USD"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.NotEmpty(errors);
            var matching = Assert.Single(errors, e => e.GetProperty("field").GetString() == "currency");
            Assert.Equal("invalid_currency", matching.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_MultipleErrors_CollectsAllStructuredErrors()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(
            client,
            ValidateDraftQuery,
            new
            {
                label = "",
                amountPaise = "-500",
                dueDate = "invalid-date",
                currency = "EUR"
            });

        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var result = doc.RootElement
                .GetProperty("data")
                .GetProperty("validateDebtEntryDraftPreview");

            Assert.False(result.GetProperty("isValid").GetBoolean());

            var errors = result.GetProperty("errors").EnumerateArray().ToList();
            Assert.Equal(4, errors.Count);
            Assert.Contains(errors, e => e.GetProperty("field").GetString() == "label" && e.GetProperty("code").GetString() == "required");
            Assert.Contains(errors, e => e.GetProperty("field").GetString() == "amount" && e.GetProperty("code").GetString() == "negative");
            Assert.Contains(errors, e => e.GetProperty("field").GetString() == "dueDate" && e.GetProperty("code").GetString() == "invalid_format");
            Assert.Contains(errors, e => e.GetProperty("field").GetString() == "currency" && e.GetProperty("code").GetString() == "invalid_currency");
        }
    }

    [Fact]
    public async Task Loopback_ValidateDebtEntryDraftPreview_IsStatelessAndZeroPersistence_PreservesAllOtherQueries()
    {
        var (client, _) = CreateLoopbackClient();

        // 1. Initial snapshot of all existing preview queries
        var initialQuery = """
            query {
              overview { currency totalOutstandingPaise asOf source }
              previewSources(limit: 1, offset: 0) { totalCount hasMore }
              previewUpcomingDue(limit: 1) { totalCount overdueCount }
              previewActivity(limit: 1, offset: 0) { totalCount }
            }
            """;
        var (_, _, doc1) = await PostGraphQLAsync(client, initialQuery);
        string overviewSource1;
        int sourcesCount1, upcomingCount1, activityCount1;
        using (doc1)
        {
            overviewSource1 = doc1.RootElement.GetProperty("data").GetProperty("overview").GetProperty("source").GetString()!;
            sourcesCount1 = doc1.RootElement.GetProperty("data").GetProperty("previewSources").GetProperty("totalCount").GetInt32();
            upcomingCount1 = doc1.RootElement.GetProperty("data").GetProperty("previewUpcomingDue").GetProperty("totalCount").GetInt32();
            activityCount1 = doc1.RootElement.GetProperty("data").GetProperty("previewActivity").GetProperty("totalCount").GetInt32();
        }

        // 2. Execute multiple draft validation queries (valid and invalid)
        for (int i = 0; i < 5; i++)
        {
            var (_, _, draftDoc) = await PostGraphQLAsync(
                client,
                ValidateDraftQuery,
                new
                {
                    label = $"Draft Entry {i}",
                    amountPaise = $"{100000 * (i + 1)}",
                    dueDate = "2026-12-25",
                    currency = "INR"
                });
            using (draftDoc)
            {
                Assert.True(draftDoc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview").GetProperty("isValid").GetBoolean());
            }
        }

        // 3. Second snapshot of all existing preview queries - must be strictly identical
        var (_, _, doc2) = await PostGraphQLAsync(client, initialQuery);
        using (doc2)
        {
            Assert.Equal(overviewSource1, doc2.RootElement.GetProperty("data").GetProperty("overview").GetProperty("source").GetString());
            Assert.Equal(sourcesCount1, doc2.RootElement.GetProperty("data").GetProperty("previewSources").GetProperty("totalCount").GetInt32());
            Assert.Equal(upcomingCount1, doc2.RootElement.GetProperty("data").GetProperty("previewUpcomingDue").GetProperty("totalCount").GetInt32());
            Assert.Equal(activityCount1, doc2.RootElement.GetProperty("data").GetProperty("previewActivity").GetProperty("totalCount").GetInt32());
        }
    }

    [Theory]
    [InlineData("mutation { validateDebtEntryDraftPreview(label: \"Test\") { isValid } }")]
    [InlineData("subscription { validateDebtEntryDraftPreview(label: \"Test\") { isValid } }")]
    public async Task Loopback_ValidateDebtEntryDraftPreview_RejectsMutationsAndSubscriptions(string forbiddenOperation)
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, rawBody, doc) = await PostGraphQLAsync(client, forbiddenOperation);

        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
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
