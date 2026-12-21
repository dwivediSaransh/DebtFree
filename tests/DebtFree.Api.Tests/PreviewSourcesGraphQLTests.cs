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

public class PreviewSourcesGraphQLTests : IDisposable
{
    private const string Sentinel = "PRIVATE_SENTINEL_PATH_OR_ACCOUNT";

    private const string PreviewSourcesQuery = """
        query PreviewSources($limit: Int, $offset: Int) {
          previewSources(limit: $limit, offset: $offset) {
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
        }
        """;

    private const string PreviewSourceByIdQuery = """
        query PreviewSourceById($id: String!) {
          previewSourceById(id: $id) {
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
              isSample
              sampleLabel
              sampleDisplayName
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
        }
        """;

    private readonly List<IDisposable> _disposables = new();

    private sealed class ThrowingPreviewSourcesRead : IPreviewSourcesRead
    {
        public PreviewValidationResult<PreviewSourcePage> GetPreviewSources(int? limit = null, int? offset = null) =>
            throw new InvalidOperationException(Sentinel);

        public PreviewValidationResult<PreviewSourceDetail?> GetPreviewSourceById(string id) =>
            throw new InvalidOperationException(Sentinel);
    }

    private (HttpClient Client, Uri BaseAddress) CreateLoopbackClient(
        IPreviewSourcesRead? overrideService = null,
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
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewSourcesRead));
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
    public async Task Loopback_PreviewSources_DefaultQuery_ServesAllSixSyntheticFixtures_AndPreservesOverview()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(client, """
            query {
              overview { currency totalOutstandingPaise asOf source }
              previewSources {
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

            var page = data.GetProperty("previewSources");
            Assert.Equal(6, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(20, page.GetProperty("limit").GetInt32());
            Assert.Equal(0, page.GetProperty("offset").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal("sample_preview", page.GetProperty("statusSlug").GetString());
            Assert.False(page.GetProperty("countInferred").GetBoolean());
            Assert.True(page.GetProperty("isSynthetic").GetBoolean());
            Assert.True(page.GetProperty("isReadOnlyPreview").GetBoolean());
            Assert.True(PreviewQueryValidation.IsProviderNeutral(page.GetProperty("displayStatus").GetString()));
            Assert.True(PreviewQueryValidation.IsProviderNeutral(page.GetProperty("coverageNotice").GetString()));

            var items = page.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(6, items.Count);
            Assert.Equal(
                ["fixture-housing-loan", "fixture-credit-card", "fixture-settled-loan", "fixture-large-bound", "fixture-crore-bound", "fixture-paise-only"],
                items.Select(i => i.GetProperty("id").GetString()!).ToArray());

            foreach (var item in items)
            {
                Assert.Equal("INR", item.GetProperty("currency").GetString());
                Assert.True(item.GetProperty("isSample").GetBoolean());
                Assert.Equal("Sample", item.GetProperty("sampleLabel").GetString());
                Assert.StartsWith("Sample · ", item.GetProperty("sampleDisplayName").GetString()!);
                Assert.False(item.GetProperty("isVerifiedSource").GetBoolean());
                Assert.Equal(PreviewContractConstants.VerificationStatusNotBankVerified, item.GetProperty("verificationStatus").GetString());
                Assert.Equal(PreviewContractConstants.ProvenanceStatusSyntheticPreview, item.GetProperty("provenanceStatus").GetString());
                Assert.True(item.GetProperty("isSynthetic").GetBoolean());

                Assert.True(PreviewQueryValidation.IsProviderNeutral(item.GetProperty("name").GetString()));
                Assert.True(PreviewQueryValidation.IsProviderNeutral(item.GetProperty("category").GetString()));
                Assert.True(PreviewQueryValidation.IsProviderNeutral(item.GetProperty("statusText").GetString()));
                Assert.True(PreviewQueryValidation.IsProviderNeutral(item.GetProperty("boundaryNote").GetString()));
                Assert.True(PreviewQueryValidation.IsProviderNeutral(item.GetProperty("details").GetString()));
            }

            var largeBound = items.Single(i => i.GetProperty("id").GetString() == "fixture-large-bound");
            Assert.Equal("999999999999999999", largeBound.GetProperty("outstandingPaise").GetString());
            Assert.Equal("1000000000", largeBound.GetProperty("minimumDuePaise").GetString());

            var settled = items.Single(i => i.GetProperty("id").GetString() == "fixture-settled-loan");
            Assert.Equal("0", settled.GetProperty("outstandingPaise").GetString());
            Assert.Equal("0", settled.GetProperty("minimumDuePaise").GetString());
        }
    }

    [Fact]
    public async Task Loopback_PreviewSources_SupportsBoundedPaginationAndOffsetBeyondEnd()
    {
        var (client, _) = CreateLoopbackClient();

        using (var first = (await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit = 2, offset = 0 })).Document)
        {
            var page = first.RootElement.GetProperty("data").GetProperty("previewSources");
            Assert.Equal(6, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(2, page.GetProperty("limit").GetInt32());
            Assert.Equal(0, page.GetProperty("offset").GetInt32());
            Assert.True(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(
                ["fixture-housing-loan", "fixture-credit-card"],
                page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()!).ToArray());
        }

        using (var middle = (await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit = 2, offset = 2 })).Document)
        {
            var page = middle.RootElement.GetProperty("data").GetProperty("previewSources");
            Assert.True(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(
                ["fixture-settled-loan", "fixture-large-bound"],
                page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()!).ToArray());
        }

        using (var tail = (await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit = 2, offset = 4 })).Document)
        {
            var page = tail.RootElement.GetProperty("data").GetProperty("previewSources");
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Equal(
                ["fixture-crore-bound", "fixture-paise-only"],
                page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()!).ToArray());
        }

        using (var pastEnd = (await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit = 10, offset = 6 })).Document)
        {
            var page = pastEnd.RootElement.GetProperty("data").GetProperty("previewSources");
            Assert.Equal(6, page.GetProperty("totalCount").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.Empty(page.GetProperty("items").EnumerateArray());
        }
    }

    [Fact]
    public async Task Loopback_PreviewSources_EmptyRepository_ReturnsEmptyPageWithoutInferringZero()
    {
        var emptyRepo = SyntheticPreviewSourcesRead.CreateFromSeeds(Array.Empty<SyntheticPreviewSourceSeed>());
        var (client, _) = CreateLoopbackClient(emptyRepo);

        var (statusCode, _, doc) = await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit = 20, offset = 0 });
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            var page = doc.RootElement.GetProperty("data").GetProperty("previewSources");
            Assert.Empty(page.GetProperty("items").EnumerateArray());
            Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
            Assert.False(page.GetProperty("hasMore").GetBoolean());
            Assert.False(page.GetProperty("countInferred").GetBoolean());
            Assert.Equal("Sample preview (0 sample fixtures)", page.GetProperty("displayStatus").GetString());
            Assert.Contains("Unknown balances are not treated as zero.", page.GetProperty("coverageNotice").GetString());
        }
    }

    [Fact]
    public async Task Loopback_PreviewSources_And_ById_PreserveNullMissingBalancesAndDates_NeverZeroOrVerified()
    {
        var repo = SyntheticPreviewSourcesRead.CreateFromSeeds(
        [
            new SyntheticPreviewSourceSeed(
                Id: "fixture-unknown-balance",
                Name: "Simulated Unreported Facility (Fixture)",
                Category: "Unreported Facility",
                Currency: "INR",
                OutstandingPaise: null,
                MinimumDuePaise: "not-a-number",
                AsOfDate: "2026-02-30",
                StatusText: "Balance unavailable in preview",
                InterestRateLabel: "Not available",
                BoundaryNote: "Missing balances remain null and never zero.",
                Details: "Synthetic fixture demonstrating null preservation for missing balances and invalid dates.",
                SourcePurpose: "Missing balance and date boundary preview",
                Limitations: ["Missing values remain unavailable"])
        ]);

        var (client, _) = CreateLoopbackClient(repo);

        using (var pageDoc = (await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit = 5, offset = 0 })).Document)
        {
            var item = Assert.Single(pageDoc.RootElement.GetProperty("data").GetProperty("previewSources").GetProperty("items").EnumerateArray());
            Assert.Equal("fixture-unknown-balance", item.GetProperty("id").GetString());
            Assert.Equal(JsonValueKind.Null, item.GetProperty("outstandingPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, item.GetProperty("minimumDuePaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, item.GetProperty("asOfDate").ValueKind);
            Assert.Equal(PreviewContractConstants.ProvenanceStatusUnavailable, item.GetProperty("provenanceStatus").GetString());
            Assert.False(item.GetProperty("isVerifiedSource").GetBoolean());
        }

        using (var detailDoc = (await PostGraphQLAsync(client, PreviewSourceByIdQuery, new { id = "fixture-unknown-balance" })).Document)
        {
            var detail = detailDoc.RootElement.GetProperty("data").GetProperty("previewSourceById");
            var provenance = detail.GetProperty("provenance");
            Assert.Equal(JsonValueKind.Null, provenance.GetProperty("asOfDate").ValueKind);
            Assert.Equal("Not available", provenance.GetProperty("asOfDisplay").GetString());
            Assert.Equal("Not available", provenance.GetProperty("sourcePurpose").GetString());
            Assert.Equal(PreviewContractConstants.ProvenanceStatusUnavailable, provenance.GetProperty("provenanceStatus").GetString());
            Assert.False(provenance.GetProperty("isVerifiedSource").GetBoolean());
            Assert.Equal(PreviewContractConstants.VerificationStatusNotBankVerified, provenance.GetProperty("verificationStatus").GetString());

            var amountOverview = provenance.GetProperty("amountOverview");
            Assert.Equal("INR", amountOverview.GetProperty("currency").GetString());
            Assert.Equal(JsonValueKind.Null, amountOverview.GetProperty("totalOutstandingPaise").ValueKind);
            Assert.Equal(JsonValueKind.Null, amountOverview.GetProperty("asOf").ValueKind);
            Assert.Equal("unavailable", amountOverview.GetProperty("source").GetString());
        }
    }

    [Fact]
    public async Task Loopback_PreviewSourceById_KnownFixture_ReturnsExplicitSyntheticProvenance()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(client, PreviewSourceByIdQuery, new { id = "fixture-housing-loan" });
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));

            var detail = doc.RootElement.GetProperty("data").GetProperty("previewSourceById");
            Assert.True(detail.GetProperty("isSynthetic").GetBoolean());
            Assert.True(detail.GetProperty("isReadOnlyPreview").GetBoolean());

            var item = detail.GetProperty("item");
            Assert.Equal("fixture-housing-loan", item.GetProperty("id").GetString());
            Assert.Equal("25000000", item.GetProperty("outstandingPaise").GetString());
            Assert.Equal("2200000", item.GetProperty("minimumDuePaise").GetString());
            Assert.Equal("2026-10-01", item.GetProperty("asOfDate").GetString());
            Assert.False(item.GetProperty("isVerifiedSource").GetBoolean());
            Assert.Equal("Not bank-verified", item.GetProperty("verificationStatus").GetString());

            var provenance = detail.GetProperty("provenance");
            Assert.Equal("fixture-housing-loan", provenance.GetProperty("fixtureId").GetString());
            Assert.Equal("2026-10-01", provenance.GetProperty("asOfDate").GetString());
            Assert.Equal("01 Oct 2026", provenance.GetProperty("asOfDisplay").GetString());
            Assert.False(provenance.GetProperty("isVerifiedSource").GetBoolean());
            Assert.Equal("Not bank-verified", provenance.GetProperty("verificationStatus").GetString());
            Assert.Equal("synthetic_preview", provenance.GetProperty("provenanceStatus").GetString());
            Assert.NotEmpty(provenance.GetProperty("limitations").EnumerateArray());

            var amountOverview = provenance.GetProperty("amountOverview");
            Assert.Equal("INR", amountOverview.GetProperty("currency").GetString());
            Assert.Equal("25000000", amountOverview.GetProperty("totalOutstandingPaise").GetString());
            Assert.Equal("manual", amountOverview.GetProperty("source").GetString());
            Assert.NotEqual("verified_source", amountOverview.GetProperty("source").GetString());
            Assert.True(DateTimeOffset.TryParse(amountOverview.GetProperty("asOf").GetString(), out var parsedAsOf));
            Assert.Equal(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero), parsedAsOf.ToUniversalTime());
        }
    }

    [Fact]
    public async Task Loopback_PreviewSourceById_UnknownValidId_ReturnsNullWithoutErrors()
    {
        var (client, _) = CreateLoopbackClient();

        var (statusCode, _, doc) = await PostGraphQLAsync(client, PreviewSourceByIdQuery, new { id = "unknown-synthetic-id" });
        using (doc)
        {
            Assert.Equal(HttpStatusCode.OK, statusCode);
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("data").GetProperty("previewSourceById").ValueKind);
        }
    }

    [Theory]
    [InlineData(0, 0, "INVALID_LIMIT", "limit")]
    [InlineData(-5, 0, "INVALID_LIMIT", "limit")]
    [InlineData(51, 0, "INVALID_LIMIT", "limit")]
    [InlineData(20, -1, "INVALID_OFFSET", "offset")]
    [InlineData(20, 1001, "INVALID_OFFSET", "offset")]
    public async Task Loopback_PreviewSources_InvalidPagination_FailsClosedWithClientSafeError(
        int limit,
        int offset,
        string expectedCode,
        string expectedField)
    {
        var (client, _) = CreateLoopbackClient();

        var (_, rawBody, doc) = await PostGraphQLAsync(client, PreviewSourcesQuery, new { limit, offset });
        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var firstError = Assert.Single(errors.EnumerateArray());
            var extensions = firstError.GetProperty("extensions");
            Assert.Equal(expectedCode, extensions.GetProperty("code").GetString());
            Assert.Equal(expectedField, extensions.GetProperty("field").GetString());
            Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(firstError.GetProperty("message").GetString()));
            Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("data").ValueKind);
            Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("acct_12345")]
    [InlineData("account-999")]
    [InlineData("user@example.com")]
    [InlineData("9876543210")]
    [InlineData("ABCDE1234F")]
    [InlineData("sample/slash")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Loopback_PreviewSourceById_InvalidOrPrivateId_FailsClosedWithoutEchoingInput(string badId)
    {
        var (client, _) = CreateLoopbackClient();

        var (_, rawBody, doc) = await PostGraphQLAsync(client, PreviewSourceByIdQuery, new { id = badId });
        using (doc)
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            var firstError = Assert.Single(errors.EnumerateArray());
            var message = firstError.GetProperty("message").GetString()!;
            var extensions = firstError.GetProperty("extensions");
            Assert.Equal("INVALID_IDENTIFIER", extensions.GetProperty("code").GetString());
            Assert.Equal("id", extensions.GetProperty("field").GetString());
            Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(message));
            if (!string.IsNullOrEmpty(badId))
            {
                Assert.DoesNotContain(badId, message, StringComparison.OrdinalIgnoreCase);
            }
            Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("data").GetProperty("previewSourceById").ValueKind);
            Assert.DoesNotContain("Exception", rawBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Loopback_ServiceFailure_RedactsSentinelAndExceptionDetails(string environment)
    {
        var (client, _) = CreateLoopbackClient(new ThrowingPreviewSourcesRead(), environment);

        foreach (var (query, vars) in new (string, object?)[]
        {
            (PreviewSourcesQuery, new { limit = 5, offset = 0 }),
            (PreviewSourceByIdQuery, new { id = "fixture-housing-loan" })
        })
        {
            var (_, rawBody, doc) = await PostGraphQLAsync(client, query, vars);
            using (doc)
            {
                Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
                Assert.NotEmpty(errors.EnumerateArray());
                Assert.DoesNotContain(Sentinel, rawBody, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("StackTrace", rawBody, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("InvalidOperationException", rawBody, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public async Task Loopback_PrivatePatternsInFixtureText_AreRedactedAndBankBrandsRejected()
    {
        var repoWithPrivateText = SyntheticPreviewSourcesRead.CreateFromSeeds(
        [
            new SyntheticPreviewSourceSeed(
                Id: "fixture-redacted",
                Name: "Simulated Facility contact@example.com",
                Category: "Preview",
                Currency: "INR",
                OutstandingPaise: "1000",
                MinimumDuePaise: "100",
                AsOfDate: "2026-10-01",
                StatusText: "Phone +91 9876543210",
                InterestRateLabel: "8.0% p.a.",
                BoundaryNote: "PAN ABCDE1234F and Aadhaar 1234 5678 9012",
                Details: "Credential token=my-secret-value",
                SourcePurpose: "Redaction verification fixture",
                Limitations: ["Redacted email owner@domain.test"])
        ]);

        var (client, _) = CreateLoopbackClient(repoWithPrivateText);
        var (_, rawBody, doc) = await PostGraphQLAsync(client, PreviewSourceByIdQuery, new { id = "fixture-redacted" });
        using (doc)
        {
            Assert.False(doc.RootElement.TryGetProperty("errors", out _));
            Assert.DoesNotContain("contact@example.com", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("9876543210", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ABCDE1234F", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("1234 5678 9012", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("my-secret-value", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("owner@domain.test", rawBody, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(PreviewContractConstants.RedactionPlaceholder, rawBody);
        }

        Assert.Throws<ArgumentException>(() => SyntheticPreviewSourcesRead.CreateFromSeeds(
        [
            new SyntheticPreviewSourceSeed(
                Id: "fixture-bank-brand",
                Name: "HDFC Sample Loan",
                Category: "Loan",
                Currency: "INR",
                OutstandingPaise: "1000",
                MinimumDuePaise: "100",
                AsOfDate: "2026-10-01",
                StatusText: "Preview",
                InterestRateLabel: "8.0%",
                BoundaryNote: "Preview",
                Details: "Preview",
                SourcePurpose: "Preview",
                Limitations: ["Preview"])
        ]));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
