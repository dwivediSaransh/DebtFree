using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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

public class SchemaBoundaryTests : IDisposable
{
    private static readonly string[] ForbiddenSurfaceTokens =
    [
        "mutation",
        "subscription",
        "auth",
        "login",
        "otp",
        "token",
        "session",
        "consent",
        "provider",
        "bank",
        "account",
        "payment",
        "pay",
        "debt",
        "upload",
        "import",
        "admin",
        "user",
        "delete",
        "create",
        "update",
        "write",
        "schedule",
        "password",
        "secret"
    ];

    private const string IntrospectionQuery = """
        query IntrospectSchemaBoundary {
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

    private readonly List<IDisposable> _disposables = new();

    private sealed class CountingOverviewService : IOverviewService
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public Overview GetOverview()
        {
            Interlocked.Increment(ref _invocations);
            return new("INR", null, null, "unavailable");
        }
    }

    private sealed class CountingPreviewSourcesRead : IPreviewSourcesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewSourcePage> GetPreviewSources(int? limit = null, int? offset = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewSourcesRead().GetPreviewSources(limit, offset);
        }

        public PreviewValidationResult<PreviewSourceDetail?> GetPreviewSourceById(string id)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewSourcesRead().GetPreviewSourceById(id);
        }
    }

    private sealed class CountingPreviewUpcomingDueRead : IPreviewUpcomingDueRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewUpcomingDueResult> GetPreviewUpcomingDue(
            int? limit = null,
            string? referenceDate = null,
            string? scenario = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewUpcomingDueRead().GetPreviewUpcomingDue(limit, referenceDate, scenario);
        }
    }

    private sealed class CountingPreviewActivityRead : IPreviewActivityRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewActivityPage> GetPreviewActivity(
            int? limit = null,
            int? offset = null,
            string? sortOrder = null,
            string? scenario = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewActivityRead().GetPreviewActivity(limit, offset, sortOrder, scenario);
        }
    }

    private sealed class CountingPreviewPayoffSummaryRead : IPreviewPayoffSummaryRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewPayoffSummaryResult> GetPreviewPayoffSummary(
            string? scenario = null,
            bool? includeDrafts = null,
            string? referenceDate = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewPayoffSummaryRead().GetPreviewPayoffSummary(scenario, includeDrafts, referenceDate);
        }
    }

    private sealed class CountingPreviewAccountCapabilitiesRead : IPreviewAccountCapabilitiesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewAccountCapabilities> GetPreviewAccountCapabilities()
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewAccountCapabilitiesRead().GetPreviewAccountCapabilities();
        }
    }

    private sealed class CountingPreviewConsentDisclosuresRead : IPreviewConsentDisclosuresRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewConsentDisclosures> GetPreviewConsentDisclosures(string? category = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewConsentDisclosuresRead().GetPreviewConsentDisclosures(category);
        }
    }

    private sealed class CountingPreviewSupportedLocalesRead : IPreviewSupportedLocalesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewSupportedLocales> GetPreviewSupportedLocales(string? locale = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewSupportedLocalesRead().GetPreviewSupportedLocales(locale);
        }
    }

    private sealed class CountingPreviewSignedOutBoundaryRead : IPreviewSignedOutBoundaryRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewSignedOutBoundary> GetPreviewSignedOutBoundary()
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewSignedOutBoundaryRead().GetPreviewSignedOutBoundary();
        }
    }

    private sealed class CountingPreviewPaymentScheduleRead : IPreviewPaymentScheduleRead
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
            return new DebtFree.Infrastructure.SyntheticPreviewPaymentScheduleRead().GetPreviewPaymentSchedule(
                strategy,
                extraMonthlyPaymentPaise,
                limit,
                offset,
                referenceDate);
        }
    }

    private sealed class CountingPreviewPayoffStrategiesRead : IPreviewPayoffStrategiesRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewPayoffStrategiesResult> GetPreviewPayoffStrategies(
            string? extraMonthlyPaymentPaise = null,
            string? referenceDate = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewPayoffStrategiesRead().GetPreviewPayoffStrategies(
                extraMonthlyPaymentPaise,
                referenceDate);
        }

        public PreviewValidationResult<PreviewInterestSavingsResult> GetPreviewInterestSavings(
            string? extraMonthlyPaymentPaise = null,
            string? strategy = null,
            string? referenceDate = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewPayoffStrategiesRead().GetPreviewInterestSavings(
                extraMonthlyPaymentPaise,
                strategy,
                referenceDate);
        }
    }

    private sealed class CountingPreviewDtiReadinessRead : IPreviewDtiReadinessRead
    {
        private int _invocations;
        public int Invocations => Volatile.Read(ref _invocations);

        public PreviewValidationResult<PreviewDtiReadinessResult> GetPreviewDtiReadiness(
            string? scenario = null,
            string? monthlyIncomePaise = null,
            string? monthlyObligationsPaise = null)
        {
            Interlocked.Increment(ref _invocations);
            return new DebtFree.Infrastructure.SyntheticPreviewDtiReadinessRead().GetPreviewDtiReadiness(
                scenario,
                monthlyIncomePaise,
                monthlyObligationsPaise);
        }
    }

    private sealed class CountingPreviewEmergencyBufferRead : IPreviewEmergencyBufferRead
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
            return new DebtFree.Infrastructure.SyntheticPreviewEmergencyBufferRead().GetPreviewEmergencyBuffer(
                scenario,
                liquidReservePaise,
                monthlyEssentialPaise,
                targetMonths);
        }
    }

    private WebApplicationFactory<Program> CreateDefaultFactory()
    {
        var factory = new WebApplicationFactory<Program>();
        _disposables.Add(factory);
        return factory;
    }

    private WebApplicationFactory<Program> CreateCountingFactory(
        out CountingOverviewService overviewService,
        out CountingPreviewSourcesRead previewSourcesService,
        out CountingPreviewUpcomingDueRead previewUpcomingDueService,
        out CountingPreviewActivityRead previewActivityService,
        out CountingPreviewPayoffSummaryRead previewPayoffSummaryService,
        out CountingPreviewAccountCapabilitiesRead previewAccountCapabilitiesService,
        out CountingPreviewConsentDisclosuresRead previewConsentDisclosuresService,
        out CountingPreviewSupportedLocalesRead previewSupportedLocalesService,
        out CountingPreviewSignedOutBoundaryRead previewSignedOutBoundaryService,
        out CountingPreviewPaymentScheduleRead previewPaymentScheduleService,
        out CountingPreviewPayoffStrategiesRead previewPayoffStrategiesService,
        out CountingPreviewDtiReadinessRead previewDtiReadinessService,
        out CountingPreviewEmergencyBufferRead previewEmergencyBufferService)
    {
        var svc = new CountingOverviewService();
        var previewSvc = new CountingPreviewSourcesRead();
        var upcomingDueSvc = new CountingPreviewUpcomingDueRead();
        var activitySvc = new CountingPreviewActivityRead();
        var payoffSummarySvc = new CountingPreviewPayoffSummaryRead();
        var accountCapabilitiesSvc = new CountingPreviewAccountCapabilitiesRead();
        var consentDisclosuresSvc = new CountingPreviewConsentDisclosuresRead();
        var supportedLocalesSvc = new CountingPreviewSupportedLocalesRead();
        var signedOutBoundarySvc = new CountingPreviewSignedOutBoundaryRead();
        var paymentScheduleSvc = new CountingPreviewPaymentScheduleRead();
        var payoffStrategiesSvc = new CountingPreviewPayoffStrategiesRead();
        var dtiReadinessSvc = new CountingPreviewDtiReadinessRead();
        var emergencyBufferSvc = new CountingPreviewEmergencyBufferRead();
        overviewService = svc;
        previewSourcesService = previewSvc;
        previewUpcomingDueService = upcomingDueSvc;
        previewActivityService = activitySvc;
        previewPayoffSummaryService = payoffSummarySvc;
        previewAccountCapabilitiesService = accountCapabilitiesSvc;
        previewConsentDisclosuresService = consentDisclosuresSvc;
        previewSupportedLocalesService = supportedLocalesSvc;
        previewSignedOutBoundaryService = signedOutBoundarySvc;
        previewPaymentScheduleService = paymentScheduleSvc;
        previewPayoffStrategiesService = payoffStrategiesSvc;
        previewDtiReadinessService = dtiReadinessSvc;
        previewEmergencyBufferService = emergencyBufferSvc;
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var overviewDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (overviewDescriptor is not null) services.Remove(overviewDescriptor);
                    services.AddSingleton<IOverviewService>(svc);

                    var previewDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewSourcesRead));
                    if (previewDescriptor is not null) services.Remove(previewDescriptor);
                    services.AddSingleton<IPreviewSourcesRead>(previewSvc);

                    var upcomingDueDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewUpcomingDueRead));
                    if (upcomingDueDescriptor is not null) services.Remove(upcomingDueDescriptor);
                    services.AddSingleton<IPreviewUpcomingDueRead>(upcomingDueSvc);

                    var activityDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewActivityRead));
                    if (activityDescriptor is not null) services.Remove(activityDescriptor);
                    services.AddSingleton<IPreviewActivityRead>(activitySvc);

                    var payoffSummaryDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPayoffSummaryRead));
                    if (payoffSummaryDescriptor is not null) services.Remove(payoffSummaryDescriptor);
                    services.AddSingleton<IPreviewPayoffSummaryRead>(payoffSummarySvc);

                    var accountCapabilitiesDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewAccountCapabilitiesRead));
                    if (accountCapabilitiesDescriptor is not null) services.Remove(accountCapabilitiesDescriptor);
                    services.AddSingleton<IPreviewAccountCapabilitiesRead>(accountCapabilitiesSvc);

                    var consentDisclosuresDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewConsentDisclosuresRead));
                    if (consentDisclosuresDescriptor is not null) services.Remove(consentDisclosuresDescriptor);
                    services.AddSingleton<IPreviewConsentDisclosuresRead>(consentDisclosuresSvc);

                    var supportedLocalesDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewSupportedLocalesRead));
                    if (supportedLocalesDescriptor is not null) services.Remove(supportedLocalesDescriptor);
                    services.AddSingleton<IPreviewSupportedLocalesRead>(supportedLocalesSvc);

                    var signedOutBoundaryDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewSignedOutBoundaryRead));
                    if (signedOutBoundaryDescriptor is not null) services.Remove(signedOutBoundaryDescriptor);
                    services.AddSingleton<IPreviewSignedOutBoundaryRead>(signedOutBoundarySvc);

                    var paymentScheduleDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPaymentScheduleRead));
                    if (paymentScheduleDescriptor is not null) services.Remove(paymentScheduleDescriptor);
                    services.AddSingleton<IPreviewPaymentScheduleRead>(paymentScheduleSvc);

                    var payoffStrategiesDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewPayoffStrategiesRead));
                    if (payoffStrategiesDescriptor is not null) services.Remove(payoffStrategiesDescriptor);
                    services.AddSingleton<IPreviewPayoffStrategiesRead>(payoffStrategiesSvc);

                    var dtiReadinessDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewDtiReadinessRead));
                    if (dtiReadinessDescriptor is not null) services.Remove(dtiReadinessDescriptor);
                    services.AddSingleton<IPreviewDtiReadinessRead>(dtiReadinessSvc);

                    var emergencyBufferDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IPreviewEmergencyBufferRead));
                    if (emergencyBufferDescriptor is not null) services.Remove(emergencyBufferDescriptor);
                    services.AddSingleton<IPreviewEmergencyBufferRead>(emergencyBufferSvc);
                });
            });
        _disposables.Add(factory);
        return factory;
    }

    private (HttpClient Client, Uri BaseAddress) CreateDefaultKestrelClient(string? environmentName = null)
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

        var addresses = factory.Services
            .GetRequiredService<IServer>()
            .Features
            .Get<IServerAddressesFeature>()!
            .Addresses;
        var address = Assert.Single(addresses);
        var uri = new Uri(address);
        Assert.Equal("http", uri.Scheme);
        Assert.Equal("127.0.0.1", uri.Host);
        Assert.True(uri.Port > 0);
        return (client, uri);
    }

    private static readonly HashSet<string> ApprovedQueryFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "validateDebtEntryDraftPreview",
        "previewPayoffSummary",
        "PreviewPayoffSummaryResult",
        "projectedDebtFreeDate",
        "projectedDebtFreeDateDisplay",
        "previewAccountCapabilities",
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

    private static void AssertNoForbiddenSurfaceName(string name, string context)
    {
        if (ApprovedQueryFields.Contains(name))
        {
            return;
        }

        foreach (var token in ForbiddenSurfaceTokens)
        {
            Assert.False(
                name.Contains(token, StringComparison.OrdinalIgnoreCase),
                $"Unexpected forbidden surface token '{token}' found in {context}: '{name}'.");
        }
    }

    private static void AssertScalarField(
        IObjectField field,
        bool expectNonNull,
        string expectedScalarName)
    {
        Assert.Empty(field.Arguments);
        Assert.False(field.Type.IsListType());

        ScalarType scalarType;
        if (expectNonNull)
        {
            var nonNull = Assert.IsAssignableFrom<NonNullType>(field.Type);
            scalarType = Assert.IsAssignableFrom<ScalarType>(nonNull.NullableType());
        }
        else
        {
            Assert.False(field.Type.IsNonNullType());
            scalarType = Assert.IsAssignableFrom<ScalarType>(field.Type);
        }

        Assert.Equal(expectedScalarName, scalarType.Name);
        Assert.Equal(TypeKind.Scalar, scalarType.Kind);
    }

    private static void AssertNonNullObjectField(
        IObjectField field,
        string expectedObjectName)
    {
        Assert.Empty(field.Arguments);
        var nonNull = Assert.IsAssignableFrom<NonNullType>(field.Type);
        var objType = Assert.IsAssignableFrom<IObjectType>(nonNull.NullableType());
        Assert.Equal(expectedObjectName, objType.Name);
    }

    private static void AssertNonNullListField(
        IObjectField field,
        string expectedElementTypeName,
        bool expectObjectElement)
    {
        Assert.Empty(field.Arguments);
        var outerNonNull = Assert.IsAssignableFrom<NonNullType>(field.Type);
        var listType = Assert.IsAssignableFrom<ListType>(outerNonNull.NullableType());
        var innerNonNull = Assert.IsAssignableFrom<NonNullType>(listType.ElementType);
        if (expectObjectElement)
        {
            var obj = Assert.IsAssignableFrom<IObjectType>(innerNonNull.NullableType());
            Assert.Equal(expectedElementTypeName, obj.Name);
        }
        else
        {
            var scalar = Assert.IsAssignableFrom<ScalarType>(innerNonNull.NullableType());
            Assert.Equal(expectedElementTypeName, scalar.Name);
        }
    }

    private static void AssertIntrospectionObjectField(
        JsonElement field,
        bool expectNonNull,
        string expectedObjectName)
    {
        Assert.Empty(field.GetProperty("args").EnumerateArray());
        var type = field.GetProperty("type");
        if (expectNonNull)
        {
            Assert.Equal("NON_NULL", type.GetProperty("kind").GetString());
            var inner = type.GetProperty("ofType");
            Assert.Equal("OBJECT", inner.GetProperty("kind").GetString());
            Assert.Equal(expectedObjectName, inner.GetProperty("name").GetString());
        }
        else
        {
            Assert.Equal("OBJECT", type.GetProperty("kind").GetString());
            Assert.Equal(expectedObjectName, type.GetProperty("name").GetString());
        }
    }

    private static void AssertIntrospectionNonNullListField(
        JsonElement field,
        string expectedElementKind,
        string expectedElementName)
    {
        Assert.Empty(field.GetProperty("args").EnumerateArray());
        var outerNonNull = field.GetProperty("type");
        Assert.Equal("NON_NULL", outerNonNull.GetProperty("kind").GetString());
        var list = outerNonNull.GetProperty("ofType");
        Assert.Equal("LIST", list.GetProperty("kind").GetString());
        var innerNonNull = list.GetProperty("ofType");
        Assert.Equal("NON_NULL", innerNonNull.GetProperty("kind").GetString());
        var element = innerNonNull.GetProperty("ofType");
        Assert.Equal(expectedElementKind, element.GetProperty("kind").GetString());
        Assert.Equal(expectedElementName, element.GetProperty("name").GetString());
    }

    private static async Task<JsonDocument> PostGraphQLAsync(
        HttpClient client,
        string query,
        HttpStatusCode? expectedStatus = null)
    {
        var response = await client.PostAsJsonAsync("/graphql", new { query });
        if (expectedStatus.HasValue)
        {
            Assert.Equal(expectedStatus.Value, response.StatusCode);
        }
        else
        {
            Assert.True((int)response.StatusCode < 500, $"Unexpected 5xx status {(int)response.StatusCode}");
        }

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        return JsonDocument.Parse(body);
    }

    private static void AssertIntrospectionSchemaMatchesBoundary(JsonElement schema)
    {
        Assert.Equal("Query", schema.GetProperty("queryType").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, schema.GetProperty("mutationType").ValueKind);
        Assert.Equal(JsonValueKind.Null, schema.GetProperty("subscriptionType").ValueKind);

        var types = schema.GetProperty("types").EnumerateArray().ToList();
        var appTypes = types
            .Where(t => !(t.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToList();

        var objectTypes = appTypes
            .Where(t => string.Equals(t.GetProperty("kind").GetString(), "OBJECT", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(
            ["AccountBoundaryNotices", "AccountSessionExpiryNotices", "ConsentBoundaryNotices", "ConsentCategoryDisclosure", "DraftFieldError", "LocalizedBoundaryCopy", "Overview", "PaymentScheduleInstallment", "PayoffStrategyOutcome", "PreviewAccountCapabilities", "PreviewActivityItem", "PreviewActivityPage", "PreviewConsentDisclosures", "PreviewDraftValidationResult", "PreviewDtiReadinessResult", "PreviewEmergencyBufferResult", "PreviewInterestSavingsResult", "PreviewLocaleOption", "PreviewPaymentScheduleResult", "PreviewPayoffStrategiesResult", "PreviewPayoffSummaryResult", "PreviewSignedOutBoundary", "PreviewSourceDetail", "PreviewSourceItem", "PreviewSourcePage", "PreviewSourceProvenance", "PreviewSupportedLocales", "PreviewUpcomingDueItem", "PreviewUpcomingDueResult", "Query", "SignedOutBoundaryNotices"],
            objectTypes.Select(t => t.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());

        Assert.DoesNotContain(appTypes, t =>
        {
            var kind = t.GetProperty("kind").GetString();
            return kind is "INPUT_OBJECT" or "INTERFACE" or "UNION" or "ENUM";
        });

        foreach (var appType in appTypes)
        {
            var typeName = appType.GetProperty("name").GetString()!;
            AssertNoForbiddenSurfaceName(typeName, "introspection type");
            if (appType.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Array)
            {
                foreach (var field in fields.EnumerateArray())
                {
                    var fieldName = field.GetProperty("name").GetString()!;
                    if (!fieldName.StartsWith("__", StringComparison.Ordinal))
                    {
                        AssertNoForbiddenSurfaceName(fieldName, $"introspection field on {typeName}");
                        foreach (var arg in field.GetProperty("args").EnumerateArray())
                        {
                            AssertNoForbiddenSurfaceName(arg.GetProperty("name").GetString()!, $"introspection arg on {typeName}.{fieldName}");
                        }
                    }
                }
            }
        }

        var queryType = objectTypes.Single(t => t.GetProperty("name").GetString() == "Query");
        var queryFields = queryType.GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["overview", "previewAccountCapabilities", "previewActivity", "previewConsentDisclosures", "previewDtiReadiness", "previewEmergencyBuffer", "previewInterestSavings", "previewPaymentSchedule", "previewPayoffStrategies", "previewPayoffSummary", "previewSignedOutBoundary", "previewSourceById", "previewSources", "previewSupportedLocales", "previewUpcomingDue", "validateDebtEntryDraftPreview"],
            queryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        var overviewQueryField = queryFields["overview"];
        Assert.Empty(overviewQueryField.GetProperty("args").EnumerateArray());
        var overviewReturnType = overviewQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", overviewReturnType.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", overviewReturnType.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("Overview", overviewReturnType.GetProperty("ofType").GetProperty("name").GetString());

        var previewSourcesField = queryFields["previewSources"];
        Assert.Equal(
            ["limit", "offset"],
            previewSourcesField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var previewSourcesReturn = previewSourcesField.GetProperty("type");
        Assert.Equal("NON_NULL", previewSourcesReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", previewSourcesReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewSourcePage", previewSourcesReturn.GetProperty("ofType").GetProperty("name").GetString());

        var previewSourceByIdField = queryFields["previewSourceById"];
        var byIdArg = Assert.Single(previewSourceByIdField.GetProperty("args").EnumerateArray());
        Assert.Equal("id", byIdArg.GetProperty("name").GetString());
        var previewSourceByIdReturn = previewSourceByIdField.GetProperty("type");
        Assert.Equal("OBJECT", previewSourceByIdReturn.GetProperty("kind").GetString());
        Assert.Equal("PreviewSourceDetail", previewSourceByIdReturn.GetProperty("name").GetString());

        var previewUpcomingDueField = queryFields["previewUpcomingDue"];
        Assert.Equal(
            ["limit", "referenceDate", "scenario"],
            previewUpcomingDueField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var previewUpcomingDueReturn = previewUpcomingDueField.GetProperty("type");
        Assert.Equal("NON_NULL", previewUpcomingDueReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", previewUpcomingDueReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewUpcomingDueResult", previewUpcomingDueReturn.GetProperty("ofType").GetProperty("name").GetString());

        var previewActivityField = queryFields["previewActivity"];
        Assert.Equal(
            ["limit", "offset", "scenario", "sortOrder"],
            previewActivityField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var previewActivityReturn = previewActivityField.GetProperty("type");
        Assert.Equal("NON_NULL", previewActivityReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", previewActivityReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewActivityPage", previewActivityReturn.GetProperty("ofType").GetProperty("name").GetString());

        var validateDraftField = queryFields["validateDebtEntryDraftPreview"];
        Assert.Equal(
            ["amountPaise", "currency", "dueDate", "label"],
            validateDraftField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var validateDraftReturn = validateDraftField.GetProperty("type");
        Assert.Equal("NON_NULL", validateDraftReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", validateDraftReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewDraftValidationResult", validateDraftReturn.GetProperty("ofType").GetProperty("name").GetString());

        var payoffSummaryField = queryFields["previewPayoffSummary"];
        Assert.Equal(
            ["includeDrafts", "referenceDate", "scenario"],
            payoffSummaryField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var payoffSummaryReturn = payoffSummaryField.GetProperty("type");
        Assert.Equal("NON_NULL", payoffSummaryReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", payoffSummaryReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewPayoffSummaryResult", payoffSummaryReturn.GetProperty("ofType").GetProperty("name").GetString());

        var accountCapabilitiesQueryField = queryFields["previewAccountCapabilities"];
        Assert.Empty(accountCapabilitiesQueryField.GetProperty("args").EnumerateArray());
        var accountCapabilitiesReturn = accountCapabilitiesQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", accountCapabilitiesReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", accountCapabilitiesReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewAccountCapabilities", accountCapabilitiesReturn.GetProperty("ofType").GetProperty("name").GetString());

        var consentDisclosuresQueryField = queryFields["previewConsentDisclosures"];
        var categoryArg = Assert.Single(consentDisclosuresQueryField.GetProperty("args").EnumerateArray());
        Assert.Equal("category", categoryArg.GetProperty("name").GetString());
        var consentDisclosuresReturn = consentDisclosuresQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", consentDisclosuresReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", consentDisclosuresReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewConsentDisclosures", consentDisclosuresReturn.GetProperty("ofType").GetProperty("name").GetString());

        var supportedLocalesQueryField = queryFields["previewSupportedLocales"];
        var localeArg = Assert.Single(supportedLocalesQueryField.GetProperty("args").EnumerateArray());
        Assert.Equal("locale", localeArg.GetProperty("name").GetString());
        var supportedLocalesReturn = supportedLocalesQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", supportedLocalesReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", supportedLocalesReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewSupportedLocales", supportedLocalesReturn.GetProperty("ofType").GetProperty("name").GetString());

        var signedOutBoundaryQueryField = queryFields["previewSignedOutBoundary"];
        Assert.Empty(signedOutBoundaryQueryField.GetProperty("args").EnumerateArray());
        var signedOutBoundaryReturn = signedOutBoundaryQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", signedOutBoundaryReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", signedOutBoundaryReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewSignedOutBoundary", signedOutBoundaryReturn.GetProperty("ofType").GetProperty("name").GetString());

        var paymentScheduleQueryField = queryFields["previewPaymentSchedule"];
        Assert.Equal(
            ["extraMonthlyPaymentPaise", "limit", "offset", "referenceDate", "strategy"],
            paymentScheduleQueryField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var paymentScheduleReturn = paymentScheduleQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", paymentScheduleReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", paymentScheduleReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewPaymentScheduleResult", paymentScheduleReturn.GetProperty("ofType").GetProperty("name").GetString());

        var payoffStrategiesQueryField = queryFields["previewPayoffStrategies"];
        Assert.Equal(
            ["extraMonthlyPaymentPaise", "referenceDate"],
            payoffStrategiesQueryField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var payoffStrategiesReturn = payoffStrategiesQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", payoffStrategiesReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", payoffStrategiesReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewPayoffStrategiesResult", payoffStrategiesReturn.GetProperty("ofType").GetProperty("name").GetString());

        var interestSavingsQueryField = queryFields["previewInterestSavings"];
        Assert.Equal(
            ["extraMonthlyPaymentPaise", "referenceDate", "strategy"],
            interestSavingsQueryField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var interestSavingsReturn = interestSavingsQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", interestSavingsReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", interestSavingsReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewInterestSavingsResult", interestSavingsReturn.GetProperty("ofType").GetProperty("name").GetString());

        var dtiReadinessQueryField = queryFields["previewDtiReadiness"];
        Assert.Equal(
            ["monthlyIncomePaise", "monthlyObligationsPaise", "scenario"],
            dtiReadinessQueryField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var dtiReadinessReturn = dtiReadinessQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", dtiReadinessReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", dtiReadinessReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewDtiReadinessResult", dtiReadinessReturn.GetProperty("ofType").GetProperty("name").GetString());

        var emergencyBufferQueryField = queryFields["previewEmergencyBuffer"];
        Assert.Equal(
            ["liquidReservePaise", "monthlyEssentialPaise", "scenario", "targetMonths"],
            emergencyBufferQueryField.GetProperty("args").EnumerateArray().Select(a => a.GetProperty("name").GetString()!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var emergencyBufferReturn = emergencyBufferQueryField.GetProperty("type");
        Assert.Equal("NON_NULL", emergencyBufferReturn.GetProperty("kind").GetString());
        Assert.Equal("OBJECT", emergencyBufferReturn.GetProperty("ofType").GetProperty("kind").GetString());
        Assert.Equal("PreviewEmergencyBufferResult", emergencyBufferReturn.GetProperty("ofType").GetProperty("name").GetString());

        var overviewType = objectTypes.Single(t => t.GetProperty("name").GetString() == "Overview");
        var overviewFields = overviewType.GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);

        Assert.Equal(
            ["asOf", "currency", "source", "totalOutstandingPaise"],
            overviewFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        AssertIntrospectionScalarField(overviewFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(overviewFields["source"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(overviewFields["totalOutstandingPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(overviewFields["asOf"], expectNonNull: false, "DateTime");

        var pageFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewSourcePage")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["countInferred", "coverageNotice", "displayStatus", "hasMore", "isReadOnlyPreview", "isSynthetic", "items", "limit", "offset", "statusSlug", "totalCount"],
            pageFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionNonNullListField(pageFields["items"], "OBJECT", "PreviewSourceItem");
        AssertIntrospectionScalarField(pageFields["totalCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(pageFields["limit"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(pageFields["offset"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(pageFields["hasMore"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(pageFields["statusSlug"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(pageFields["displayStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(pageFields["coverageNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(pageFields["countInferred"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(pageFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(pageFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");

        var itemFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewSourceItem")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["asOfDate", "boundaryNote", "category", "currency", "details", "id", "interestRateLabel", "isSample", "isSynthetic", "isVerifiedSource", "minimumDuePaise", "name", "outstandingPaise", "provenanceStatus", "sampleDisplayName", "sampleLabel", "statusText", "verificationStatus"],
            itemFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(itemFields["id"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["name"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["category"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["outstandingPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(itemFields["minimumDuePaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(itemFields["asOfDate"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(itemFields["statusText"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["interestRateLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["boundaryNote"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["details"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["isSample"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(itemFields["sampleLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["sampleDisplayName"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(itemFields["verificationStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(itemFields["isSynthetic"], expectNonNull: true, "Boolean");

        var provenanceFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewSourceProvenance")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["amountOverview", "asOfDate", "asOfDisplay", "fixtureId", "isVerifiedSource", "limitations", "provenanceStatus", "sourcePurpose", "verificationStatus"],
            provenanceFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(provenanceFields["fixtureId"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(provenanceFields["sourcePurpose"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(provenanceFields["asOfDate"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(provenanceFields["asOfDisplay"], expectNonNull: true, "String");
        AssertIntrospectionNonNullListField(provenanceFields["limitations"], "SCALAR", "String");
        AssertIntrospectionScalarField(provenanceFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(provenanceFields["verificationStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(provenanceFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionObjectField(provenanceFields["amountOverview"], expectNonNull: true, "Overview");

        var detailFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewSourceDetail")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["isReadOnlyPreview", "isSynthetic", "item", "provenance"],
            detailFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionObjectField(detailFields["item"], expectNonNull: true, "PreviewSourceItem");
        AssertIntrospectionObjectField(detailFields["provenance"], expectNonNull: true, "PreviewSourceProvenance");
        AssertIntrospectionScalarField(detailFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(detailFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");

        var upcomingDueResultFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewUpcomingDueResult")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleStateCopy", "actionsUnavailableNotice", "dueStateKind", "foundationStatus", "hasMore", "isPreviewMode", "isReadOnlyPreview", "isSynthetic", "items", "knownDateCount", "overdueCount", "referenceDate", "referenceDateDisplay", "scenario", "stateBadge", "stateExplanation", "statusLabel", "totalCount", "unknownCount"],
            upcomingDueResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(upcomingDueResultFields["isPreviewMode"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueResultFields["scenario"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["dueStateKind"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["foundationStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["statusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["stateBadge"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["stateExplanation"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["accessibleStateCopy"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["referenceDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueResultFields["referenceDateDisplay"], expectNonNull: true, "String");
        AssertIntrospectionNonNullListField(upcomingDueResultFields["items"], "OBJECT", "PreviewUpcomingDueItem");
        AssertIntrospectionScalarField(upcomingDueResultFields["totalCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(upcomingDueResultFields["hasMore"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueResultFields["knownDateCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(upcomingDueResultFields["unknownCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(upcomingDueResultFields["overdueCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(upcomingDueResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueResultFields["actionsUnavailableNotice"], expectNonNull: true, "String");

        var upcomingDueItemFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewUpcomingDueItem")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleSummary", "amountDisplay", "amountPaise", "category", "currency", "daysPastReference", "dueDate", "dueDateDisplay", "dueStatusLabel", "id", "isAmountUnknown", "isDateUnknown", "isOverdue", "isSynthetic", "label", "pastDueContextLabel", "readOnlyNotice", "temporalStatus"],
            upcomingDueItemFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(upcomingDueItemFields["id"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["label"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["category"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["dueDate"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["dueDateDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["isDateUnknown"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueItemFields["temporalStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["isOverdue"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueItemFields["daysPastReference"], expectNonNull: false, "Int");
        AssertIntrospectionScalarField(upcomingDueItemFields["pastDueContextLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["dueStatusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["accessibleSummary"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["amountPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["amountDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(upcomingDueItemFields["isAmountUnknown"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueItemFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(upcomingDueItemFields["readOnlyNotice"], expectNonNull: true, "String");

        var activityPageFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewActivityPage")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleStateCopy", "datedCount", "foundationStatus", "hasMore", "isReadOnlyPreview", "isSynthetic", "items", "limit", "offset", "readOnlyNotice", "scenario", "sortOrder", "stateBadge", "stateExplanation", "statusLabel", "timelineStateKind", "totalCount", "unknownDateCount"],
            activityPageFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(activityPageFields["scenario"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["sortOrder"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["timelineStateKind"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["foundationStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["statusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["stateBadge"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["stateExplanation"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityPageFields["accessibleStateCopy"], expectNonNull: true, "String");
        AssertIntrospectionNonNullListField(activityPageFields["items"], "OBJECT", "PreviewActivityItem");
        AssertIntrospectionScalarField(activityPageFields["totalCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(activityPageFields["limit"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(activityPageFields["offset"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(activityPageFields["hasMore"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(activityPageFields["datedCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(activityPageFields["unknownDateCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(activityPageFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(activityPageFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(activityPageFields["readOnlyNotice"], expectNonNull: true, "String");

        var activityItemFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewActivityItem")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleSummary", "actionKind", "actionKindLabel", "amountPaise", "boundaryNotice", "currency", "dateStatusLabel", "detail", "fixtureTimestamp", "id", "isAmountUnknown", "isNonTransactional", "isSynthetic", "isTimestampUnknown", "label", "monetaryLabel", "provenanceLabel", "sampleBadge", "syntheticId", "timestampDisplay"],
            activityItemFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(activityItemFields["id"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["syntheticId"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["sampleBadge"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["actionKind"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["actionKindLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["label"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["detail"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["fixtureTimestamp"], expectNonNull: false, "DateTime");
        AssertIntrospectionScalarField(activityItemFields["timestampDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["isTimestampUnknown"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(activityItemFields["dateStatusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["amountPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(activityItemFields["monetaryLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["isAmountUnknown"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(activityItemFields["provenanceLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["accessibleSummary"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(activityItemFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(activityItemFields["isNonTransactional"], expectNonNull: true, "Boolean");

        var draftResultType = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewDraftValidationResult");
        var draftResultFields = draftResultType.GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["amountPaise", "boundaryNotice", "currency", "dueDate", "dueDateDisplay", "errors", "formattedAmount", "isDateUnknown", "isNonTransactional", "isOverdue", "isReadOnlyPreview", "isSynthetic", "isValid", "label"],
            draftResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(draftResultFields["isValid"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(draftResultFields["label"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(draftResultFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(draftResultFields["amountPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(draftResultFields["formattedAmount"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(draftResultFields["dueDate"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(draftResultFields["dueDateDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(draftResultFields["isDateUnknown"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(draftResultFields["isOverdue"], expectNonNull: true, "Boolean");
        AssertIntrospectionNonNullListField(draftResultFields["errors"], "OBJECT", "DraftFieldError");
        AssertIntrospectionScalarField(draftResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(draftResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(draftResultFields["isNonTransactional"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(draftResultFields["boundaryNotice"], expectNonNull: true, "String");

        var draftErrorType = objectTypes.Single(t => t.GetProperty("name").GetString() == "DraftFieldError");
        var draftErrorFields = draftErrorType.GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibilityMessage", "code", "field", "message"],
            draftErrorFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(draftErrorFields["field"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(draftErrorFields["code"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(draftErrorFields["message"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(draftErrorFields["accessibilityMessage"], expectNonNull: true, "String");

        var payoffSummaryType = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewPayoffSummaryResult");
        var payoffSummaryFields = payoffSummaryType.GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["aprStatus", "boundaryNotice", "bureauScoreStatus", "creditScoreStatus", "currency", "earliestDueDate", "earliestDueDateDisplay", "estimatedInterestDisplay", "estimatedInterestPaise", "formattedTotalOutstanding", "isEarliestDateUnknown", "isReadOnlyPreview", "isSynthetic", "overdueCount", "projectedDebtFreeDate", "projectedDebtFreeDateDisplay", "projectionStatus", "provenanceStatus", "recommendationNotice", "strategyRecommendation", "totalCombinedCount", "totalDraftCount", "totalOutstandingPaise", "totalSourceCount"],
            payoffSummaryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(payoffSummaryFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["totalOutstandingPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["formattedTotalOutstanding"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["totalDraftCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(payoffSummaryFields["totalSourceCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(payoffSummaryFields["totalCombinedCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(payoffSummaryFields["earliestDueDate"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["earliestDueDateDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["isEarliestDateUnknown"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(payoffSummaryFields["overdueCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(payoffSummaryFields["projectionStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["projectedDebtFreeDate"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["projectedDebtFreeDateDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["estimatedInterestPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["estimatedInterestDisplay"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["aprStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["creditScoreStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["bureauScoreStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["strategyRecommendation"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["recommendationNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(payoffSummaryFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(payoffSummaryFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffSummaryFields["provenanceStatus"], expectNonNull: true, "String");

        var accountCapabilitiesFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewAccountCapabilities")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["authFlowAvailable", "boundaryNotices", "canSignIn", "osSecureStoreReady", "pendingWiring", "pkceReady", "sessionExpiryNotices", "sessionStatus", "storageKind"],
            accountCapabilitiesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(accountCapabilitiesFields["sessionStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountCapabilitiesFields["canSignIn"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(accountCapabilitiesFields["authFlowAvailable"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(accountCapabilitiesFields["storageKind"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountCapabilitiesFields["pkceReady"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(accountCapabilitiesFields["osSecureStoreReady"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(accountCapabilitiesFields["pendingWiring"], expectNonNull: true, "Boolean");
        AssertIntrospectionObjectField(accountCapabilitiesFields["boundaryNotices"], expectNonNull: true, "AccountBoundaryNotices");
        AssertIntrospectionObjectField(accountCapabilitiesFields["sessionExpiryNotices"], expectNonNull: false, "AccountSessionExpiryNotices");

        var accountBoundaryNoticesFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "AccountBoundaryNotices")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["authFlowBlockedMessage", "helpWiringNotice", "loginUnavailableMessage", "noCredentialStorageNotice", "panelTitle", "sessionLabel", "statusLabel", "storageLimitationMessage"],
            accountBoundaryNoticesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["panelTitle"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["statusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["sessionLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["loginUnavailableMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["authFlowBlockedMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["storageLimitationMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["helpWiringNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(accountBoundaryNoticesFields["noCredentialStorageNotice"], expectNonNull: true, "String");

        var sessionExpiryNoticesFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "AccountSessionExpiryNotices")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["bannerTitle", "expiryMessage", "helpExpiryNotice", "noRevocationClaim", "staleAsyncGuard", "statusLabel"],
            sessionExpiryNoticesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(sessionExpiryNoticesFields["bannerTitle"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(sessionExpiryNoticesFields["statusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(sessionExpiryNoticesFields["expiryMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(sessionExpiryNoticesFields["noRevocationClaim"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(sessionExpiryNoticesFields["staleAsyncGuard"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(sessionExpiryNoticesFields["helpExpiryNotice"], expectNonNull: true, "String");

        var consentDisclosuresFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewConsentDisclosures")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotices", "categories"],
            consentDisclosuresFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionNonNullListField(consentDisclosuresFields["categories"], "OBJECT", "ConsentCategoryDisclosure");
        AssertIntrospectionObjectField(consentDisclosuresFields["boundaryNotices"], expectNonNull: true, "ConsentBoundaryNotices");

        var consentCategoryFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "ConsentCategoryDisclosure")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibilityLabel", "actionLabel", "category", "defaultState", "isNonBlocking", "label", "notice", "storageScope", "subtitle"],
            consentCategoryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(consentCategoryFields["category"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentCategoryFields["label"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentCategoryFields["subtitle"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentCategoryFields["defaultState"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(consentCategoryFields["isNonBlocking"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(consentCategoryFields["storageScope"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentCategoryFields["notice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentCategoryFields["actionLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentCategoryFields["accessibilityLabel"], expectNonNull: true, "String");

        var consentBoundaryNoticesFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "ConsentBoundaryNotices")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["actionBlockedConsentOff", "decliningNeverBlocksBrowsing", "defaultOffExplanation", "noTelemetryActivated", "toggleDoesNotImplyBankPermission", "withdrawalClearsLocalIntentOnly"],
            consentBoundaryNoticesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(consentBoundaryNoticesFields["toggleDoesNotImplyBankPermission"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentBoundaryNoticesFields["decliningNeverBlocksBrowsing"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentBoundaryNoticesFields["noTelemetryActivated"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentBoundaryNoticesFields["defaultOffExplanation"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentBoundaryNoticesFields["withdrawalClearsLocalIntentOnly"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(consentBoundaryNoticesFields["actionBlockedConsentOff"], expectNonNull: true, "String");

        var supportedLocalesFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewSupportedLocales")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["defaultLocale", "localeOptions", "localizedBoundaryCopy", "supportedLocales"],
            supportedLocalesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionNonNullListField(supportedLocalesFields["supportedLocales"], "SCALAR", "String");
        AssertIntrospectionScalarField(supportedLocalesFields["defaultLocale"], expectNonNull: true, "String");
        AssertIntrospectionNonNullListField(supportedLocalesFields["localeOptions"], "OBJECT", "PreviewLocaleOption");
        AssertIntrospectionNonNullListField(supportedLocalesFields["localizedBoundaryCopy"], "OBJECT", "LocalizedBoundaryCopy");

        var localeOptionFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewLocaleOption")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibilityLabel", "id", "isDraftTranslation", "label", "nativeLabel", "reviewStatus"],
            localeOptionFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(localeOptionFields["id"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localeOptionFields["label"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localeOptionFields["nativeLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localeOptionFields["isDraftTranslation"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(localeOptionFields["reviewStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localeOptionFields["accessibilityLabel"], expectNonNull: true, "String");

        var localizedBoundaryCopyFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "LocalizedBoundaryCopy")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["draftTranslationDisclaimer", "locale", "localePilotScopeNotice", "nonRecommendationNotice", "syntheticPreviewNotice"],
            localizedBoundaryCopyFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(localizedBoundaryCopyFields["locale"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localizedBoundaryCopyFields["nonRecommendationNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localizedBoundaryCopyFields["syntheticPreviewNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(localizedBoundaryCopyFields["draftTranslationDisclaimer"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(localizedBoundaryCopyFields["localePilotScopeNotice"], expectNonNull: true, "String");

        var signedOutBoundaryFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewSignedOutBoundary")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotices", "guestModeActive", "offlineReady", "resetControlAvailable", "storageKind", "zeroPersistence"],
            signedOutBoundaryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(signedOutBoundaryFields["guestModeActive"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(signedOutBoundaryFields["offlineReady"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(signedOutBoundaryFields["storageKind"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutBoundaryFields["zeroPersistence"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(signedOutBoundaryFields["resetControlAvailable"], expectNonNull: true, "Boolean");
        AssertIntrospectionObjectField(signedOutBoundaryFields["boundaryNotices"], expectNonNull: true, "SignedOutBoundaryNotices");

        var signedOutNoticesFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "SignedOutBoundaryNotices")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["authFlowBlockedMessage", "helpWiringNotice", "loginUnavailableMessage", "noCredentialStorageNotice", "offlineReadyNotice", "resetNotice", "storageLimitationMessage"],
            signedOutNoticesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(signedOutNoticesFields["loginUnavailableMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutNoticesFields["authFlowBlockedMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutNoticesFields["storageLimitationMessage"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutNoticesFields["helpWiringNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutNoticesFields["noCredentialStorageNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutNoticesFields["resetNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(signedOutNoticesFields["offlineReadyNotice"], expectNonNull: true, "String");

        var paymentScheduleResultFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewPaymentScheduleResult")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotice", "currency", "debtFreeDate", "extraMonthlyPaymentPaise", "hasMore", "installmentCount", "installments", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "limit", "offset", "provenanceStatus", "recommendationNotice", "referenceDate", "strategy", "totalCount", "totalInterestPaise", "totalPaidPaise", "totalPrincipalPaise"],
            paymentScheduleResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(paymentScheduleResultFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["strategy"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["extraMonthlyPaymentPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["referenceDate"], expectNonNull: true, "String");
        AssertIntrospectionNonNullListField(paymentScheduleResultFields["installments"], "OBJECT", "PaymentScheduleInstallment");
        AssertIntrospectionScalarField(paymentScheduleResultFields["installmentCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(paymentScheduleResultFields["totalCount"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(paymentScheduleResultFields["limit"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(paymentScheduleResultFields["offset"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(paymentScheduleResultFields["hasMore"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(paymentScheduleResultFields["totalPrincipalPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["totalInterestPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["totalPaidPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["debtFreeDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(paymentScheduleResultFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(paymentScheduleResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(paymentScheduleResultFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(paymentScheduleResultFields["recommendationNotice"], expectNonNull: true, "String");

        var installmentFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PaymentScheduleInstallment")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["dueDate", "installmentNumber", "interestPaise", "principalPaise", "remainingBalancePaise", "totalPaise"],
            installmentFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(installmentFields["installmentNumber"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(installmentFields["dueDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(installmentFields["principalPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(installmentFields["interestPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(installmentFields["totalPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(installmentFields["remainingBalancePaise"], expectNonNull: true, "String");

        var payoffStrategiesResultFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewPayoffStrategiesResult")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["avalanche", "boundaryNotice", "currency", "extraMonthlyPaymentPaise", "interestDifferencePaise", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "monthsDifference", "provenanceStatus", "recommendationNotice", "referenceDate", "snowball"],
            payoffStrategiesResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(payoffStrategiesResultFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["referenceDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["extraMonthlyPaymentPaise"], expectNonNull: true, "String");
        AssertIntrospectionObjectField(payoffStrategiesResultFields["snowball"], expectNonNull: true, "PayoffStrategyOutcome");
        AssertIntrospectionObjectField(payoffStrategiesResultFields["avalanche"], expectNonNull: true, "PayoffStrategyOutcome");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["interestDifferencePaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["monthsDifference"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffStrategiesResultFields["recommendationNotice"], expectNonNull: true, "String");

        var payoffOutcomeFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PayoffStrategyOutcome")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["debtFreeDate", "orderingRule", "payoffMonths", "strategy", "totalInterestPaise", "totalPaidPaise", "totalPrincipalPaise"],
            payoffOutcomeFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(payoffOutcomeFields["strategy"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffOutcomeFields["orderingRule"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffOutcomeFields["payoffMonths"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(payoffOutcomeFields["totalInterestPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffOutcomeFields["totalPrincipalPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffOutcomeFields["totalPaidPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(payoffOutcomeFields["debtFreeDate"], expectNonNull: true, "String");

        var interestSavingsResultFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewInterestSavingsResult")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["acceleratedDebtFreeDate", "acceleratedPayoffMonths", "acceleratedTotalInterestPaise", "baselineDebtFreeDate", "baselinePayoffMonths", "baselineTotalInterestPaise", "boundaryNotice", "currency", "extraMonthlyPaymentPaise", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "monthsSaved", "provenanceStatus", "recommendationNotice", "referenceDate", "strategy", "totalInterestSavedPaise"],
            interestSavingsResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(interestSavingsResultFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["strategy"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["referenceDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["extraMonthlyPaymentPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["baselinePayoffMonths"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(interestSavingsResultFields["baselineTotalInterestPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["baselineDebtFreeDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["acceleratedPayoffMonths"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(interestSavingsResultFields["acceleratedTotalInterestPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["acceleratedDebtFreeDate"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["totalInterestSavedPaise"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["monthsSaved"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(interestSavingsResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(interestSavingsResultFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(interestSavingsResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(interestSavingsResultFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(interestSavingsResultFields["recommendationNotice"], expectNonNull: true, "String");

        var dtiReadinessResultFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewDtiReadinessResult")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["band", "bandLabel", "boundaryNotice", "currency", "dtiBasisPoints", "healthyThresholdBps", "isAvailable", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "moderateUpperThresholdBps", "monthlyIncomePaise", "monthlyObligationsPaise", "provenanceStatus", "recommendationNotice", "scenario", "unavailableReason"],
            dtiReadinessResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(dtiReadinessResultFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["scenario"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["monthlyIncomePaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["monthlyObligationsPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["dtiBasisPoints"], expectNonNull: false, "Int");
        AssertIntrospectionScalarField(dtiReadinessResultFields["band"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["bandLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["isAvailable"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(dtiReadinessResultFields["unavailableReason"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["healthyThresholdBps"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(dtiReadinessResultFields["moderateUpperThresholdBps"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(dtiReadinessResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(dtiReadinessResultFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(dtiReadinessResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(dtiReadinessResultFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(dtiReadinessResultFields["recommendationNotice"], expectNonNull: true, "String");

        var emergencyBufferResultFields = objectTypes.Single(t => t.GetProperty("name").GetString() == "PreviewEmergencyBufferResult")
            .GetProperty("fields").EnumerateArray()
            .Where(f => !(f.GetProperty("name").GetString() ?? string.Empty).StartsWith("__", StringComparison.Ordinal))
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotice", "bufferStatus", "coverageMonthsTenths", "currency", "isAvailable", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "liquidReservePaise", "monthlyEssentialPaise", "provenanceStatus", "recommendationNotice", "scenario", "shortfallOrSurplusPaise", "shortfallPaise", "statusLabel", "surplusPaise", "targetBufferPaise", "targetMonths", "unavailableReason"],
            emergencyBufferResultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertIntrospectionScalarField(emergencyBufferResultFields["currency"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["scenario"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["targetMonths"], expectNonNull: true, "Int");
        AssertIntrospectionScalarField(emergencyBufferResultFields["liquidReservePaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["monthlyEssentialPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["targetBufferPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["shortfallOrSurplusPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["shortfallPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["surplusPaise"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["coverageMonthsTenths"], expectNonNull: false, "Int");
        AssertIntrospectionScalarField(emergencyBufferResultFields["bufferStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["statusLabel"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["isAvailable"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(emergencyBufferResultFields["unavailableReason"], expectNonNull: false, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(emergencyBufferResultFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(emergencyBufferResultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertIntrospectionScalarField(emergencyBufferResultFields["provenanceStatus"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertIntrospectionScalarField(emergencyBufferResultFields["recommendationNotice"], expectNonNull: true, "String");
    }

    private static void AssertIntrospectionScalarField(
        JsonElement field,
        bool expectNonNull,
        string expectedScalarName)
    {
        Assert.Empty(field.GetProperty("args").EnumerateArray());
        var type = field.GetProperty("type");
        if (expectNonNull)
        {
            Assert.Equal("NON_NULL", type.GetProperty("kind").GetString());
            var inner = type.GetProperty("ofType");
            Assert.Equal("SCALAR", inner.GetProperty("kind").GetString());
            Assert.Equal(expectedScalarName, inner.GetProperty("name").GetString());
        }
        else
        {
            Assert.Equal("SCALAR", type.GetProperty("kind").GetString());
            Assert.Equal(expectedScalarName, type.GetProperty("name").GetString());
        }
    }

    [Fact]
    public async Task RegisteredSchema_ExposesOnlyAcceptedReadOnlyQueries_AndNoMutationOrSubscription()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        Assert.NotNull(schema.QueryType);
        Assert.Equal("Query", schema.QueryType.Name);
        Assert.Null(schema.MutationType);
        Assert.Null(schema.SubscriptionType);

        var appQueryFields = schema.QueryType.Fields
            .Where(f => !f.IsIntrospectionField)
            .ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["overview", "previewAccountCapabilities", "previewActivity", "previewConsentDisclosures", "previewDtiReadiness", "previewEmergencyBuffer", "previewInterestSavings", "previewPaymentSchedule", "previewPayoffStrategies", "previewPayoffSummary", "previewSignedOutBoundary", "previewSourceById", "previewSources", "previewSupportedLocales", "previewUpcomingDue", "validateDebtEntryDraftPreview"],
            appQueryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        var overviewField = appQueryFields["overview"];
        Assert.Empty(overviewField.Arguments);
        var nonNullOverviewReturn = Assert.IsAssignableFrom<NonNullType>(overviewField.Type);
        var overviewReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullOverviewReturn.NullableType());
        Assert.Equal("Overview", overviewReturnObject.Name);

        var previewSourcesField = appQueryFields["previewSources"];
        Assert.Equal(
            ["limit", "offset"],
            previewSourcesField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        var limitArgScalar = Assert.IsAssignableFrom<ScalarType>(previewSourcesField.Arguments["limit"].Type);
        Assert.Equal("Int", limitArgScalar.Name);
        var offsetArgScalar = Assert.IsAssignableFrom<ScalarType>(previewSourcesField.Arguments["offset"].Type);
        Assert.Equal("Int", offsetArgScalar.Name);
        var nonNullPageReturn = Assert.IsAssignableFrom<NonNullType>(previewSourcesField.Type);
        var pageReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullPageReturn.NullableType());
        Assert.Equal("PreviewSourcePage", pageReturnObject.Name);

        var previewSourceByIdField = appQueryFields["previewSourceById"];
        var idArg = Assert.Single(previewSourceByIdField.Arguments);
        Assert.Equal("id", idArg.Name);
        var idArgNonNull = Assert.IsAssignableFrom<NonNullType>(idArg.Type);
        var idArgScalar = Assert.IsAssignableFrom<ScalarType>(idArgNonNull.NullableType());
        Assert.Equal("String", idArgScalar.Name);
        Assert.False(previewSourceByIdField.Type.IsNonNullType());
        var detailReturnObject = Assert.IsAssignableFrom<IObjectType>(previewSourceByIdField.Type);
        Assert.Equal("PreviewSourceDetail", detailReturnObject.Name);

        var previewUpcomingDueField = appQueryFields["previewUpcomingDue"];
        Assert.Equal(
            ["limit", "referenceDate", "scenario"],
            previewUpcomingDueField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("Int", Assert.IsAssignableFrom<ScalarType>(previewUpcomingDueField.Arguments["limit"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(previewUpcomingDueField.Arguments["referenceDate"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(previewUpcomingDueField.Arguments["scenario"].Type).Name);
        var nonNullUpcomingReturn = Assert.IsAssignableFrom<NonNullType>(previewUpcomingDueField.Type);
        var upcomingReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullUpcomingReturn.NullableType());
        Assert.Equal("PreviewUpcomingDueResult", upcomingReturnObject.Name);

        var previewActivityField = appQueryFields["previewActivity"];
        Assert.Equal(
            ["limit", "offset", "scenario", "sortOrder"],
            previewActivityField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("Int", Assert.IsAssignableFrom<ScalarType>(previewActivityField.Arguments["limit"].Type).Name);
        Assert.Equal("Int", Assert.IsAssignableFrom<ScalarType>(previewActivityField.Arguments["offset"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(previewActivityField.Arguments["sortOrder"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(previewActivityField.Arguments["scenario"].Type).Name);
        var nonNullActivityReturn = Assert.IsAssignableFrom<NonNullType>(previewActivityField.Type);
        var activityReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullActivityReturn.NullableType());
        Assert.Equal("PreviewActivityPage", activityReturnObject.Name);

        var validateDraftField = appQueryFields["validateDebtEntryDraftPreview"];
        Assert.Equal(
            ["amountPaise", "currency", "dueDate", "label"],
            validateDraftField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(validateDraftField.Arguments["label"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(validateDraftField.Arguments["amountPaise"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(validateDraftField.Arguments["dueDate"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(validateDraftField.Arguments["currency"].Type).Name);
        var nonNullDraftReturn = Assert.IsAssignableFrom<NonNullType>(validateDraftField.Type);
        var draftReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullDraftReturn.NullableType());
        Assert.Equal("PreviewDraftValidationResult", draftReturnObject.Name);

        var payoffSummaryField = appQueryFields["previewPayoffSummary"];
        Assert.Equal(
            ["includeDrafts", "referenceDate", "scenario"],
            payoffSummaryField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(payoffSummaryField.Arguments["scenario"].Type).Name);
        Assert.Equal("Boolean", Assert.IsAssignableFrom<ScalarType>(payoffSummaryField.Arguments["includeDrafts"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(payoffSummaryField.Arguments["referenceDate"].Type).Name);
        var nonNullSummaryReturn = Assert.IsAssignableFrom<NonNullType>(payoffSummaryField.Type);
        var summaryReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullSummaryReturn.NullableType());
        Assert.Equal("PreviewPayoffSummaryResult", summaryReturnObject.Name);

        var accountCapabilitiesField = appQueryFields["previewAccountCapabilities"];
        Assert.Empty(accountCapabilitiesField.Arguments);
        var nonNullCapabilitiesReturn = Assert.IsAssignableFrom<NonNullType>(accountCapabilitiesField.Type);
        var capabilitiesReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullCapabilitiesReturn.NullableType());
        Assert.Equal("PreviewAccountCapabilities", capabilitiesReturnObject.Name);

        var consentDisclosuresField = appQueryFields["previewConsentDisclosures"];
        var consentCategoryArg = Assert.Single(consentDisclosuresField.Arguments);
        Assert.Equal("category", consentCategoryArg.Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(consentCategoryArg.Type).Name);
        var nonNullDisclosuresReturn = Assert.IsAssignableFrom<NonNullType>(consentDisclosuresField.Type);
        var disclosuresReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullDisclosuresReturn.NullableType());
        Assert.Equal("PreviewConsentDisclosures", disclosuresReturnObject.Name);

        var supportedLocalesField = appQueryFields["previewSupportedLocales"];
        var supportedLocaleArg = Assert.Single(supportedLocalesField.Arguments);
        Assert.Equal("locale", supportedLocaleArg.Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(supportedLocaleArg.Type).Name);
        var nonNullLocalesReturn = Assert.IsAssignableFrom<NonNullType>(supportedLocalesField.Type);
        var localesReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullLocalesReturn.NullableType());
        Assert.Equal("PreviewSupportedLocales", localesReturnObject.Name);

        var signedOutBoundaryField = appQueryFields["previewSignedOutBoundary"];
        Assert.Empty(signedOutBoundaryField.Arguments);
        var nonNullSignedOutReturn = Assert.IsAssignableFrom<NonNullType>(signedOutBoundaryField.Type);
        var signedOutReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullSignedOutReturn.NullableType());
        Assert.Equal("PreviewSignedOutBoundary", signedOutReturnObject.Name);

        var paymentScheduleField = appQueryFields["previewPaymentSchedule"];
        Assert.Equal(
            ["extraMonthlyPaymentPaise", "limit", "offset", "referenceDate", "strategy"],
            paymentScheduleField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(paymentScheduleField.Arguments["strategy"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(paymentScheduleField.Arguments["extraMonthlyPaymentPaise"].Type).Name);
        Assert.Equal("Int", Assert.IsAssignableFrom<ScalarType>(paymentScheduleField.Arguments["limit"].Type).Name);
        Assert.Equal("Int", Assert.IsAssignableFrom<ScalarType>(paymentScheduleField.Arguments["offset"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(paymentScheduleField.Arguments["referenceDate"].Type).Name);
        var nonNullPaymentScheduleReturn = Assert.IsAssignableFrom<NonNullType>(paymentScheduleField.Type);
        var paymentScheduleReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullPaymentScheduleReturn.NullableType());
        Assert.Equal("PreviewPaymentScheduleResult", paymentScheduleReturnObject.Name);

        var payoffStrategiesField = appQueryFields["previewPayoffStrategies"];
        Assert.Equal(
            ["extraMonthlyPaymentPaise", "referenceDate"],
            payoffStrategiesField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(payoffStrategiesField.Arguments["extraMonthlyPaymentPaise"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(payoffStrategiesField.Arguments["referenceDate"].Type).Name);
        var nonNullPayoffStrategiesReturn = Assert.IsAssignableFrom<NonNullType>(payoffStrategiesField.Type);
        var payoffStrategiesReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullPayoffStrategiesReturn.NullableType());
        Assert.Equal("PreviewPayoffStrategiesResult", payoffStrategiesReturnObject.Name);

        var interestSavingsField = appQueryFields["previewInterestSavings"];
        Assert.Equal(
            ["extraMonthlyPaymentPaise", "referenceDate", "strategy"],
            interestSavingsField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(interestSavingsField.Arguments["extraMonthlyPaymentPaise"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(interestSavingsField.Arguments["strategy"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(interestSavingsField.Arguments["referenceDate"].Type).Name);
        var nonNullInterestSavingsReturn = Assert.IsAssignableFrom<NonNullType>(interestSavingsField.Type);
        var interestSavingsReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullInterestSavingsReturn.NullableType());
        Assert.Equal("PreviewInterestSavingsResult", interestSavingsReturnObject.Name);

        var dtiReadinessField = appQueryFields["previewDtiReadiness"];
        Assert.Equal(
            ["monthlyIncomePaise", "monthlyObligationsPaise", "scenario"],
            dtiReadinessField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(dtiReadinessField.Arguments["scenario"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(dtiReadinessField.Arguments["monthlyIncomePaise"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(dtiReadinessField.Arguments["monthlyObligationsPaise"].Type).Name);
        var nonNullDtiReadinessReturn = Assert.IsAssignableFrom<NonNullType>(dtiReadinessField.Type);
        var dtiReadinessReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullDtiReadinessReturn.NullableType());
        Assert.Equal("PreviewDtiReadinessResult", dtiReadinessReturnObject.Name);

        var emergencyBufferField = appQueryFields["previewEmergencyBuffer"];
        Assert.Equal(
            ["liquidReservePaise", "monthlyEssentialPaise", "scenario", "targetMonths"],
            emergencyBufferField.Arguments.Select(a => a.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(emergencyBufferField.Arguments["scenario"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(emergencyBufferField.Arguments["liquidReservePaise"].Type).Name);
        Assert.Equal("String", Assert.IsAssignableFrom<ScalarType>(emergencyBufferField.Arguments["monthlyEssentialPaise"].Type).Name);
        Assert.Equal("Int", Assert.IsAssignableFrom<ScalarType>(emergencyBufferField.Arguments["targetMonths"].Type).Name);
        var nonNullEmergencyBufferReturn = Assert.IsAssignableFrom<NonNullType>(emergencyBufferField.Type);
        var emergencyBufferReturnObject = Assert.IsAssignableFrom<IObjectType>(nonNullEmergencyBufferReturn.NullableType());
        Assert.Equal("PreviewEmergencyBufferResult", emergencyBufferReturnObject.Name);

        var appTypes = schema.Types
            .Where(t => !t.Name.StartsWith("__", StringComparison.Ordinal))
            .ToList();

        var appObjectTypes = appTypes
            .OfType<IObjectType>()
            .Select(t => t.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            ["AccountBoundaryNotices", "AccountSessionExpiryNotices", "ConsentBoundaryNotices", "ConsentCategoryDisclosure", "DraftFieldError", "LocalizedBoundaryCopy", "Overview", "PaymentScheduleInstallment", "PayoffStrategyOutcome", "PreviewAccountCapabilities", "PreviewActivityItem", "PreviewActivityPage", "PreviewConsentDisclosures", "PreviewDraftValidationResult", "PreviewDtiReadinessResult", "PreviewEmergencyBufferResult", "PreviewInterestSavingsResult", "PreviewLocaleOption", "PreviewPaymentScheduleResult", "PreviewPayoffStrategiesResult", "PreviewPayoffSummaryResult", "PreviewSignedOutBoundary", "PreviewSourceDetail", "PreviewSourceItem", "PreviewSourcePage", "PreviewSourceProvenance", "PreviewSupportedLocales", "PreviewUpcomingDueItem", "PreviewUpcomingDueResult", "Query", "SignedOutBoundaryNotices"],
            appObjectTypes);

        Assert.DoesNotContain(
            appTypes,
            t => t is IInputObjectType or IInterfaceType or IUnionType or IEnumType);

        Assert.All(appTypes, t => Assert.True(t is IObjectType or ScalarType));

        foreach (var type in appTypes)
        {
            AssertNoForbiddenSurfaceName(type.Name, "schema type");
            if (type is IObjectType objType)
            {
                foreach (var field in objType.Fields.Where(f => !f.IsIntrospectionField))
                {
                    AssertNoForbiddenSurfaceName(field.Name, $"schema field on {type.Name}");
                    foreach (var arg in field.Arguments)
                    {
                        AssertNoForbiddenSurfaceName(arg.Name, $"schema arg on {type.Name}.{field.Name}");
                    }
                }
            }
        }
    }

    [Fact]
    public async Task RegisteredSchema_PreviewSourceTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var pageFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewSourcePage")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["countInferred", "coverageNotice", "displayStatus", "hasMore", "isReadOnlyPreview", "isSynthetic", "items", "limit", "offset", "statusSlug", "totalCount"],
            pageFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertNonNullListField(pageFields["items"], "PreviewSourceItem", expectObjectElement: true);
        AssertScalarField(pageFields["totalCount"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["limit"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["offset"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["hasMore"], expectNonNull: true, "Boolean");
        AssertScalarField(pageFields["statusSlug"], expectNonNull: true, "String");
        AssertScalarField(pageFields["displayStatus"], expectNonNull: true, "String");
        AssertScalarField(pageFields["coverageNotice"], expectNonNull: true, "String");
        AssertScalarField(pageFields["countInferred"], expectNonNull: true, "Boolean");
        AssertScalarField(pageFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(pageFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");

        var itemFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewSourceItem")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["asOfDate", "boundaryNote", "category", "currency", "details", "id", "interestRateLabel", "isSample", "isSynthetic", "isVerifiedSource", "minimumDuePaise", "name", "outstandingPaise", "provenanceStatus", "sampleDisplayName", "sampleLabel", "statusText", "verificationStatus"],
            itemFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(itemFields["id"], expectNonNull: true, "String");
        AssertScalarField(itemFields["name"], expectNonNull: true, "String");
        AssertScalarField(itemFields["category"], expectNonNull: true, "String");
        AssertScalarField(itemFields["currency"], expectNonNull: true, "String");
        AssertScalarField(itemFields["outstandingPaise"], expectNonNull: false, "String");
        AssertScalarField(itemFields["minimumDuePaise"], expectNonNull: false, "String");
        AssertScalarField(itemFields["asOfDate"], expectNonNull: false, "String");
        AssertScalarField(itemFields["statusText"], expectNonNull: true, "String");
        AssertScalarField(itemFields["interestRateLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["boundaryNote"], expectNonNull: true, "String");
        AssertScalarField(itemFields["details"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isSample"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["sampleLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["sampleDisplayName"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["verificationStatus"], expectNonNull: true, "String");
        AssertScalarField(itemFields["provenanceStatus"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isSynthetic"], expectNonNull: true, "Boolean");

        var provenanceFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewSourceProvenance")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["amountOverview", "asOfDate", "asOfDisplay", "fixtureId", "isVerifiedSource", "limitations", "provenanceStatus", "sourcePurpose", "verificationStatus"],
            provenanceFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(provenanceFields["fixtureId"], expectNonNull: true, "String");
        AssertScalarField(provenanceFields["sourcePurpose"], expectNonNull: true, "String");
        AssertScalarField(provenanceFields["asOfDate"], expectNonNull: false, "String");
        AssertScalarField(provenanceFields["asOfDisplay"], expectNonNull: true, "String");
        AssertNonNullListField(provenanceFields["limitations"], "String", expectObjectElement: false);
        AssertScalarField(provenanceFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(provenanceFields["verificationStatus"], expectNonNull: true, "String");
        AssertScalarField(provenanceFields["provenanceStatus"], expectNonNull: true, "String");
        AssertNonNullObjectField(provenanceFields["amountOverview"], "Overview");

        var detailFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewSourceDetail")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["isReadOnlyPreview", "isSynthetic", "item", "provenance"],
            detailFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertNonNullObjectField(detailFields["item"], "PreviewSourceItem");
        AssertNonNullObjectField(detailFields["provenance"], "PreviewSourceProvenance");
        AssertScalarField(detailFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(detailFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewUpcomingDueTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var resultFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewUpcomingDueResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleStateCopy", "actionsUnavailableNotice", "dueStateKind", "foundationStatus", "hasMore", "isPreviewMode", "isReadOnlyPreview", "isSynthetic", "items", "knownDateCount", "overdueCount", "referenceDate", "referenceDateDisplay", "scenario", "stateBadge", "stateExplanation", "statusLabel", "totalCount", "unknownCount"],
            resultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(resultFields["isPreviewMode"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["scenario"], expectNonNull: true, "String");
        AssertScalarField(resultFields["dueStateKind"], expectNonNull: true, "String");
        AssertScalarField(resultFields["foundationStatus"], expectNonNull: true, "String");
        AssertScalarField(resultFields["statusLabel"], expectNonNull: true, "String");
        AssertScalarField(resultFields["stateBadge"], expectNonNull: true, "String");
        AssertScalarField(resultFields["stateExplanation"], expectNonNull: true, "String");
        AssertScalarField(resultFields["accessibleStateCopy"], expectNonNull: true, "String");
        AssertScalarField(resultFields["referenceDate"], expectNonNull: true, "String");
        AssertScalarField(resultFields["referenceDateDisplay"], expectNonNull: true, "String");
        AssertNonNullListField(resultFields["items"], "PreviewUpcomingDueItem", expectObjectElement: true);
        AssertScalarField(resultFields["totalCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["hasMore"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["knownDateCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["unknownCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["overdueCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["actionsUnavailableNotice"], expectNonNull: true, "String");

        var itemFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewUpcomingDueItem")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleSummary", "amountDisplay", "amountPaise", "category", "currency", "daysPastReference", "dueDate", "dueDateDisplay", "dueStatusLabel", "id", "isAmountUnknown", "isDateUnknown", "isOverdue", "isSynthetic", "label", "pastDueContextLabel", "readOnlyNotice", "temporalStatus"],
            itemFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(itemFields["id"], expectNonNull: true, "String");
        AssertScalarField(itemFields["label"], expectNonNull: true, "String");
        AssertScalarField(itemFields["category"], expectNonNull: true, "String");
        AssertScalarField(itemFields["currency"], expectNonNull: true, "String");
        AssertScalarField(itemFields["dueDate"], expectNonNull: false, "String");
        AssertScalarField(itemFields["dueDateDisplay"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isDateUnknown"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["temporalStatus"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isOverdue"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["daysPastReference"], expectNonNull: false, "Int");
        AssertScalarField(itemFields["pastDueContextLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["dueStatusLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["accessibleSummary"], expectNonNull: true, "String");
        AssertScalarField(itemFields["amountPaise"], expectNonNull: false, "String");
        AssertScalarField(itemFields["amountDisplay"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isAmountUnknown"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["readOnlyNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewActivityTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var pageFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewActivityPage")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleStateCopy", "datedCount", "foundationStatus", "hasMore", "isReadOnlyPreview", "isSynthetic", "items", "limit", "offset", "readOnlyNotice", "scenario", "sortOrder", "stateBadge", "stateExplanation", "statusLabel", "timelineStateKind", "totalCount", "unknownDateCount"],
            pageFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(pageFields["scenario"], expectNonNull: true, "String");
        AssertScalarField(pageFields["sortOrder"], expectNonNull: true, "String");
        AssertScalarField(pageFields["timelineStateKind"], expectNonNull: true, "String");
        AssertScalarField(pageFields["foundationStatus"], expectNonNull: true, "String");
        AssertScalarField(pageFields["statusLabel"], expectNonNull: true, "String");
        AssertScalarField(pageFields["stateBadge"], expectNonNull: true, "String");
        AssertScalarField(pageFields["stateExplanation"], expectNonNull: true, "String");
        AssertScalarField(pageFields["accessibleStateCopy"], expectNonNull: true, "String");
        AssertNonNullListField(pageFields["items"], "PreviewActivityItem", expectObjectElement: true);
        AssertScalarField(pageFields["totalCount"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["limit"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["offset"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["hasMore"], expectNonNull: true, "Boolean");
        AssertScalarField(pageFields["datedCount"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["unknownDateCount"], expectNonNull: true, "Int");
        AssertScalarField(pageFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(pageFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(pageFields["readOnlyNotice"], expectNonNull: true, "String");

        var itemFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewActivityItem")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibleSummary", "actionKind", "actionKindLabel", "amountPaise", "boundaryNotice", "currency", "dateStatusLabel", "detail", "fixtureTimestamp", "id", "isAmountUnknown", "isNonTransactional", "isSynthetic", "isTimestampUnknown", "label", "monetaryLabel", "provenanceLabel", "sampleBadge", "syntheticId", "timestampDisplay"],
            itemFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(itemFields["id"], expectNonNull: true, "String");
        AssertScalarField(itemFields["syntheticId"], expectNonNull: true, "String");
        AssertScalarField(itemFields["sampleBadge"], expectNonNull: true, "String");
        AssertScalarField(itemFields["actionKind"], expectNonNull: true, "String");
        AssertScalarField(itemFields["actionKindLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["label"], expectNonNull: true, "String");
        AssertScalarField(itemFields["detail"], expectNonNull: true, "String");
        AssertScalarField(itemFields["fixtureTimestamp"], expectNonNull: false, "DateTime");
        AssertScalarField(itemFields["timestampDisplay"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isTimestampUnknown"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["dateStatusLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["currency"], expectNonNull: true, "String");
        AssertScalarField(itemFields["amountPaise"], expectNonNull: false, "String");
        AssertScalarField(itemFields["monetaryLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isAmountUnknown"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["provenanceLabel"], expectNonNull: true, "String");
        AssertScalarField(itemFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(itemFields["accessibleSummary"], expectNonNull: true, "String");
        AssertScalarField(itemFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(itemFields["isNonTransactional"], expectNonNull: true, "Boolean");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewDraftTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var resultFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewDraftValidationResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["amountPaise", "boundaryNotice", "currency", "dueDate", "dueDateDisplay", "errors", "formattedAmount", "isDateUnknown", "isNonTransactional", "isOverdue", "isReadOnlyPreview", "isSynthetic", "isValid", "label"],
            resultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(resultFields["isValid"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["label"], expectNonNull: false, "String");
        AssertScalarField(resultFields["currency"], expectNonNull: true, "String");
        AssertScalarField(resultFields["amountPaise"], expectNonNull: false, "String");
        AssertScalarField(resultFields["formattedAmount"], expectNonNull: true, "String");
        AssertScalarField(resultFields["dueDate"], expectNonNull: false, "String");
        AssertScalarField(resultFields["dueDateDisplay"], expectNonNull: true, "String");
        AssertScalarField(resultFields["isDateUnknown"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isOverdue"], expectNonNull: true, "Boolean");
        AssertNonNullListField(resultFields["errors"], "DraftFieldError", expectObjectElement: true);
        AssertScalarField(resultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isNonTransactional"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["boundaryNotice"], expectNonNull: true, "String");

        var errorFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "DraftFieldError")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibilityMessage", "code", "field", "message"],
            errorFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(errorFields["field"], expectNonNull: true, "String");
        AssertScalarField(errorFields["code"], expectNonNull: true, "String");
        AssertScalarField(errorFields["message"], expectNonNull: true, "String");
        AssertScalarField(errorFields["accessibilityMessage"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewPayoffSummaryTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var resultFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewPayoffSummaryResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["aprStatus", "boundaryNotice", "bureauScoreStatus", "creditScoreStatus", "currency", "earliestDueDate", "earliestDueDateDisplay", "estimatedInterestDisplay", "estimatedInterestPaise", "formattedTotalOutstanding", "isEarliestDateUnknown", "isReadOnlyPreview", "isSynthetic", "overdueCount", "projectedDebtFreeDate", "projectedDebtFreeDateDisplay", "projectionStatus", "provenanceStatus", "recommendationNotice", "strategyRecommendation", "totalCombinedCount", "totalDraftCount", "totalOutstandingPaise", "totalSourceCount"],
            resultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(resultFields["currency"], expectNonNull: true, "String");
        AssertScalarField(resultFields["totalOutstandingPaise"], expectNonNull: false, "String");
        AssertScalarField(resultFields["formattedTotalOutstanding"], expectNonNull: true, "String");
        AssertScalarField(resultFields["totalDraftCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["totalSourceCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["totalCombinedCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["earliestDueDate"], expectNonNull: false, "String");
        AssertScalarField(resultFields["earliestDueDateDisplay"], expectNonNull: true, "String");
        AssertScalarField(resultFields["isEarliestDateUnknown"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["overdueCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["projectionStatus"], expectNonNull: true, "String");
        AssertScalarField(resultFields["projectedDebtFreeDate"], expectNonNull: false, "String");
        AssertScalarField(resultFields["projectedDebtFreeDateDisplay"], expectNonNull: true, "String");
        AssertScalarField(resultFields["estimatedInterestPaise"], expectNonNull: false, "String");
        AssertScalarField(resultFields["estimatedInterestDisplay"], expectNonNull: true, "String");
        AssertScalarField(resultFields["aprStatus"], expectNonNull: true, "String");
        AssertScalarField(resultFields["creditScoreStatus"], expectNonNull: true, "String");
        AssertScalarField(resultFields["bureauScoreStatus"], expectNonNull: true, "String");
        AssertScalarField(resultFields["strategyRecommendation"], expectNonNull: true, "String");
        AssertScalarField(resultFields["recommendationNotice"], expectNonNull: true, "String");
        AssertScalarField(resultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(resultFields["provenanceStatus"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewAccountCapabilitiesTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var capFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewAccountCapabilities")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["authFlowAvailable", "boundaryNotices", "canSignIn", "osSecureStoreReady", "pendingWiring", "pkceReady", "sessionExpiryNotices", "sessionStatus", "storageKind"],
            capFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(capFields["sessionStatus"], expectNonNull: true, "String");
        AssertScalarField(capFields["canSignIn"], expectNonNull: true, "Boolean");
        AssertScalarField(capFields["authFlowAvailable"], expectNonNull: true, "Boolean");
        AssertScalarField(capFields["storageKind"], expectNonNull: true, "String");
        AssertScalarField(capFields["pkceReady"], expectNonNull: true, "Boolean");
        AssertScalarField(capFields["osSecureStoreReady"], expectNonNull: true, "Boolean");
        AssertScalarField(capFields["pendingWiring"], expectNonNull: true, "Boolean");
        AssertNonNullObjectField(capFields["boundaryNotices"], "AccountBoundaryNotices");
        Assert.Empty(capFields["sessionExpiryNotices"].Arguments);
        Assert.False(capFields["sessionExpiryNotices"].Type.IsNonNullType());
        var expiryObj = Assert.IsAssignableFrom<IObjectType>(capFields["sessionExpiryNotices"].Type);
        Assert.Equal("AccountSessionExpiryNotices", expiryObj.Name);

        var boundaryFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "AccountBoundaryNotices")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["authFlowBlockedMessage", "helpWiringNotice", "loginUnavailableMessage", "noCredentialStorageNotice", "panelTitle", "sessionLabel", "statusLabel", "storageLimitationMessage"],
            boundaryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(boundaryFields["panelTitle"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["statusLabel"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["sessionLabel"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["loginUnavailableMessage"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["authFlowBlockedMessage"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["storageLimitationMessage"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["helpWiringNotice"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["noCredentialStorageNotice"], expectNonNull: true, "String");

        var expiryFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "AccountSessionExpiryNotices")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["bannerTitle", "expiryMessage", "helpExpiryNotice", "noRevocationClaim", "staleAsyncGuard", "statusLabel"],
            expiryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(expiryFields["bannerTitle"], expectNonNull: true, "String");
        AssertScalarField(expiryFields["statusLabel"], expectNonNull: true, "String");
        AssertScalarField(expiryFields["expiryMessage"], expectNonNull: true, "String");
        AssertScalarField(expiryFields["noRevocationClaim"], expectNonNull: true, "String");
        AssertScalarField(expiryFields["staleAsyncGuard"], expectNonNull: true, "String");
        AssertScalarField(expiryFields["helpExpiryNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewConsentDisclosuresTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var disclosuresFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewConsentDisclosures")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotices", "categories"],
            disclosuresFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertNonNullListField(disclosuresFields["categories"], "ConsentCategoryDisclosure", expectObjectElement: true);
        AssertNonNullObjectField(disclosuresFields["boundaryNotices"], "ConsentBoundaryNotices");

        var categoryFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "ConsentCategoryDisclosure")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibilityLabel", "actionLabel", "category", "defaultState", "isNonBlocking", "label", "notice", "storageScope", "subtitle"],
            categoryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(categoryFields["category"], expectNonNull: true, "String");
        AssertScalarField(categoryFields["label"], expectNonNull: true, "String");
        AssertScalarField(categoryFields["subtitle"], expectNonNull: true, "String");
        AssertScalarField(categoryFields["defaultState"], expectNonNull: true, "Boolean");
        AssertScalarField(categoryFields["isNonBlocking"], expectNonNull: true, "Boolean");
        AssertScalarField(categoryFields["storageScope"], expectNonNull: true, "String");
        AssertScalarField(categoryFields["notice"], expectNonNull: true, "String");
        AssertScalarField(categoryFields["actionLabel"], expectNonNull: true, "String");
        AssertScalarField(categoryFields["accessibilityLabel"], expectNonNull: true, "String");

        var boundaryFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "ConsentBoundaryNotices")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["actionBlockedConsentOff", "decliningNeverBlocksBrowsing", "defaultOffExplanation", "noTelemetryActivated", "toggleDoesNotImplyBankPermission", "withdrawalClearsLocalIntentOnly"],
            boundaryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(boundaryFields["toggleDoesNotImplyBankPermission"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["decliningNeverBlocksBrowsing"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["noTelemetryActivated"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["defaultOffExplanation"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["withdrawalClearsLocalIntentOnly"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["actionBlockedConsentOff"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewSupportedLocalesTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var supportedLocalesFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewSupportedLocales")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["defaultLocale", "localeOptions", "localizedBoundaryCopy", "supportedLocales"],
            supportedLocalesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertNonNullListField(supportedLocalesFields["supportedLocales"], "String", expectObjectElement: false);
        AssertScalarField(supportedLocalesFields["defaultLocale"], expectNonNull: true, "String");
        AssertNonNullListField(supportedLocalesFields["localeOptions"], "PreviewLocaleOption", expectObjectElement: true);
        AssertNonNullListField(supportedLocalesFields["localizedBoundaryCopy"], "LocalizedBoundaryCopy", expectObjectElement: true);

        var localeOptionFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewLocaleOption")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["accessibilityLabel", "id", "isDraftTranslation", "label", "nativeLabel", "reviewStatus"],
            localeOptionFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(localeOptionFields["id"], expectNonNull: true, "String");
        AssertScalarField(localeOptionFields["label"], expectNonNull: true, "String");
        AssertScalarField(localeOptionFields["nativeLabel"], expectNonNull: true, "String");
        AssertScalarField(localeOptionFields["isDraftTranslation"], expectNonNull: true, "Boolean");
        AssertScalarField(localeOptionFields["reviewStatus"], expectNonNull: true, "String");
        AssertScalarField(localeOptionFields["accessibilityLabel"], expectNonNull: true, "String");

        var boundaryCopyFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "LocalizedBoundaryCopy")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["draftTranslationDisclaimer", "locale", "localePilotScopeNotice", "nonRecommendationNotice", "syntheticPreviewNotice"],
            boundaryCopyFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(boundaryCopyFields["locale"], expectNonNull: true, "String");
        AssertScalarField(boundaryCopyFields["nonRecommendationNotice"], expectNonNull: true, "String");
        AssertScalarField(boundaryCopyFields["syntheticPreviewNotice"], expectNonNull: true, "String");
        AssertScalarField(boundaryCopyFields["draftTranslationDisclaimer"], expectNonNull: false, "String");
        AssertScalarField(boundaryCopyFields["localePilotScopeNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewSignedOutBoundaryTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var boundaryFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewSignedOutBoundary")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotices", "guestModeActive", "offlineReady", "resetControlAvailable", "storageKind", "zeroPersistence"],
            boundaryFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(boundaryFields["guestModeActive"], expectNonNull: true, "Boolean");
        AssertScalarField(boundaryFields["offlineReady"], expectNonNull: true, "Boolean");
        AssertScalarField(boundaryFields["storageKind"], expectNonNull: true, "String");
        AssertScalarField(boundaryFields["zeroPersistence"], expectNonNull: true, "Boolean");
        AssertScalarField(boundaryFields["resetControlAvailable"], expectNonNull: true, "Boolean");
        AssertNonNullObjectField(boundaryFields["boundaryNotices"], "SignedOutBoundaryNotices");

        var noticesFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "SignedOutBoundaryNotices")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["authFlowBlockedMessage", "helpWiringNotice", "loginUnavailableMessage", "noCredentialStorageNotice", "offlineReadyNotice", "resetNotice", "storageLimitationMessage"],
            noticesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(noticesFields["loginUnavailableMessage"], expectNonNull: true, "String");
        AssertScalarField(noticesFields["authFlowBlockedMessage"], expectNonNull: true, "String");
        AssertScalarField(noticesFields["storageLimitationMessage"], expectNonNull: true, "String");
        AssertScalarField(noticesFields["helpWiringNotice"], expectNonNull: true, "String");
        AssertScalarField(noticesFields["noCredentialStorageNotice"], expectNonNull: true, "String");
        AssertScalarField(noticesFields["resetNotice"], expectNonNull: true, "String");
        AssertScalarField(noticesFields["offlineReadyNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewPaymentScheduleTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var resultFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewPaymentScheduleResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotice", "currency", "debtFreeDate", "extraMonthlyPaymentPaise", "hasMore", "installmentCount", "installments", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "limit", "offset", "provenanceStatus", "recommendationNotice", "referenceDate", "strategy", "totalCount", "totalInterestPaise", "totalPaidPaise", "totalPrincipalPaise"],
            resultFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(resultFields["currency"], expectNonNull: true, "String");
        AssertScalarField(resultFields["strategy"], expectNonNull: true, "String");
        AssertScalarField(resultFields["extraMonthlyPaymentPaise"], expectNonNull: true, "String");
        AssertScalarField(resultFields["referenceDate"], expectNonNull: true, "String");
        AssertNonNullListField(resultFields["installments"], "PaymentScheduleInstallment", expectObjectElement: true);
        AssertScalarField(resultFields["installmentCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["totalCount"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["limit"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["offset"], expectNonNull: true, "Int");
        AssertScalarField(resultFields["hasMore"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["totalPrincipalPaise"], expectNonNull: true, "String");
        AssertScalarField(resultFields["totalInterestPaise"], expectNonNull: true, "String");
        AssertScalarField(resultFields["totalPaidPaise"], expectNonNull: true, "String");
        AssertScalarField(resultFields["debtFreeDate"], expectNonNull: true, "String");
        AssertScalarField(resultFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(resultFields["provenanceStatus"], expectNonNull: true, "String");
        AssertScalarField(resultFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(resultFields["recommendationNotice"], expectNonNull: true, "String");

        var installmentFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PaymentScheduleInstallment")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["dueDate", "installmentNumber", "interestPaise", "principalPaise", "remainingBalancePaise", "totalPaise"],
            installmentFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(installmentFields["installmentNumber"], expectNonNull: true, "Int");
        AssertScalarField(installmentFields["dueDate"], expectNonNull: true, "String");
        AssertScalarField(installmentFields["principalPaise"], expectNonNull: true, "String");
        AssertScalarField(installmentFields["interestPaise"], expectNonNull: true, "String");
        AssertScalarField(installmentFields["totalPaise"], expectNonNull: true, "String");
        AssertScalarField(installmentFields["remainingBalancePaise"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewPayoffStrategiesAndSavingsTypes_MatchAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var strategiesFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewPayoffStrategiesResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["avalanche", "boundaryNotice", "currency", "extraMonthlyPaymentPaise", "interestDifferencePaise", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "monthsDifference", "provenanceStatus", "recommendationNotice", "referenceDate", "snowball"],
            strategiesFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(strategiesFields["currency"], expectNonNull: true, "String");
        AssertScalarField(strategiesFields["referenceDate"], expectNonNull: true, "String");
        AssertScalarField(strategiesFields["extraMonthlyPaymentPaise"], expectNonNull: true, "String");
        AssertNonNullObjectField(strategiesFields["snowball"], "PayoffStrategyOutcome");
        AssertNonNullObjectField(strategiesFields["avalanche"], "PayoffStrategyOutcome");
        AssertScalarField(strategiesFields["interestDifferencePaise"], expectNonNull: true, "String");
        AssertScalarField(strategiesFields["monthsDifference"], expectNonNull: true, "Int");
        AssertScalarField(strategiesFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(strategiesFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(strategiesFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(strategiesFields["provenanceStatus"], expectNonNull: true, "String");
        AssertScalarField(strategiesFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(strategiesFields["recommendationNotice"], expectNonNull: true, "String");

        var outcomeFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PayoffStrategyOutcome")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["debtFreeDate", "orderingRule", "payoffMonths", "strategy", "totalInterestPaise", "totalPaidPaise", "totalPrincipalPaise"],
            outcomeFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(outcomeFields["strategy"], expectNonNull: true, "String");
        AssertScalarField(outcomeFields["orderingRule"], expectNonNull: true, "String");
        AssertScalarField(outcomeFields["payoffMonths"], expectNonNull: true, "Int");
        AssertScalarField(outcomeFields["totalInterestPaise"], expectNonNull: true, "String");
        AssertScalarField(outcomeFields["totalPrincipalPaise"], expectNonNull: true, "String");
        AssertScalarField(outcomeFields["totalPaidPaise"], expectNonNull: true, "String");
        AssertScalarField(outcomeFields["debtFreeDate"], expectNonNull: true, "String");

        var savingsFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewInterestSavingsResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["acceleratedDebtFreeDate", "acceleratedPayoffMonths", "acceleratedTotalInterestPaise", "baselineDebtFreeDate", "baselinePayoffMonths", "baselineTotalInterestPaise", "boundaryNotice", "currency", "extraMonthlyPaymentPaise", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "monthsSaved", "provenanceStatus", "recommendationNotice", "referenceDate", "strategy", "totalInterestSavedPaise"],
            savingsFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(savingsFields["currency"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["strategy"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["referenceDate"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["extraMonthlyPaymentPaise"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["baselinePayoffMonths"], expectNonNull: true, "Int");
        AssertScalarField(savingsFields["baselineTotalInterestPaise"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["baselineDebtFreeDate"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["acceleratedPayoffMonths"], expectNonNull: true, "Int");
        AssertScalarField(savingsFields["acceleratedTotalInterestPaise"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["acceleratedDebtFreeDate"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["totalInterestSavedPaise"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["monthsSaved"], expectNonNull: true, "Int");
        AssertScalarField(savingsFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(savingsFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(savingsFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(savingsFields["provenanceStatus"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(savingsFields["recommendationNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewDtiReadinessResult_MatchesAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var dtiFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewDtiReadinessResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["band", "bandLabel", "boundaryNotice", "currency", "dtiBasisPoints", "healthyThresholdBps", "isAvailable", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "moderateUpperThresholdBps", "monthlyIncomePaise", "monthlyObligationsPaise", "provenanceStatus", "recommendationNotice", "scenario", "unavailableReason"],
            dtiFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(dtiFields["currency"], expectNonNull: true, "String");
        AssertScalarField(dtiFields["scenario"], expectNonNull: true, "String");
        AssertScalarField(dtiFields["monthlyIncomePaise"], expectNonNull: false, "String");
        AssertScalarField(dtiFields["monthlyObligationsPaise"], expectNonNull: false, "String");
        AssertScalarField(dtiFields["dtiBasisPoints"], expectNonNull: false, "Int");
        AssertScalarField(dtiFields["band"], expectNonNull: true, "String");
        AssertScalarField(dtiFields["bandLabel"], expectNonNull: true, "String");
        AssertScalarField(dtiFields["isAvailable"], expectNonNull: true, "Boolean");
        AssertScalarField(dtiFields["unavailableReason"], expectNonNull: false, "String");
        AssertScalarField(dtiFields["healthyThresholdBps"], expectNonNull: true, "Int");
        AssertScalarField(dtiFields["moderateUpperThresholdBps"], expectNonNull: true, "Int");
        AssertScalarField(dtiFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(dtiFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(dtiFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(dtiFields["provenanceStatus"], expectNonNull: true, "String");
        AssertScalarField(dtiFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(dtiFields["recommendationNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_PreviewEmergencyBufferResult_MatchesAcceptedContractFieldsAndNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var bufferFields = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "PreviewEmergencyBufferResult")
            .Fields.Where(f => !f.IsIntrospectionField).ToDictionary(f => f.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["boundaryNotice", "bufferStatus", "coverageMonthsTenths", "currency", "isAvailable", "isReadOnlyPreview", "isSynthetic", "isVerifiedSource", "liquidReservePaise", "monthlyEssentialPaise", "provenanceStatus", "recommendationNotice", "scenario", "shortfallOrSurplusPaise", "shortfallPaise", "statusLabel", "surplusPaise", "targetBufferPaise", "targetMonths", "unavailableReason"],
            bufferFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        AssertScalarField(bufferFields["currency"], expectNonNull: true, "String");
        AssertScalarField(bufferFields["scenario"], expectNonNull: true, "String");
        AssertScalarField(bufferFields["targetMonths"], expectNonNull: true, "Int");
        AssertScalarField(bufferFields["liquidReservePaise"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["monthlyEssentialPaise"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["targetBufferPaise"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["shortfallOrSurplusPaise"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["shortfallPaise"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["surplusPaise"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["coverageMonthsTenths"], expectNonNull: false, "Int");
        AssertScalarField(bufferFields["bufferStatus"], expectNonNull: true, "String");
        AssertScalarField(bufferFields["statusLabel"], expectNonNull: true, "String");
        AssertScalarField(bufferFields["isAvailable"], expectNonNull: true, "Boolean");
        AssertScalarField(bufferFields["unavailableReason"], expectNonNull: false, "String");
        AssertScalarField(bufferFields["isSynthetic"], expectNonNull: true, "Boolean");
        AssertScalarField(bufferFields["isVerifiedSource"], expectNonNull: true, "Boolean");
        AssertScalarField(bufferFields["isReadOnlyPreview"], expectNonNull: true, "Boolean");
        AssertScalarField(bufferFields["provenanceStatus"], expectNonNull: true, "String");
        AssertScalarField(bufferFields["boundaryNotice"], expectNonNull: true, "String");
        AssertScalarField(bufferFields["recommendationNotice"], expectNonNull: true, "String");
    }

    [Fact]
    public async Task RegisteredSchema_OverviewFields_MatchExactMoneyStringAndDateTimeNullability()
    {
        var factory = CreateDefaultFactory();
        var resolver = factory.Services.GetRequiredService<IRequestExecutorResolver>();
        var executor = await resolver.GetRequestExecutorAsync();
        var schema = executor.Schema;

        var overviewType = Assert.Single(schema.Types.OfType<IObjectType>(), t => t.Name == "Overview");
        var appFields = overviewType.Fields
            .Where(f => !f.IsIntrospectionField)
            .ToDictionary(f => f.Name, StringComparer.Ordinal);

        Assert.Equal(
            ["asOf", "currency", "source", "totalOutstandingPaise"],
            appFields.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());

        AssertScalarField(appFields["currency"], expectNonNull: true, "String");
        AssertScalarField(appFields["source"], expectNonNull: true, "String");
        AssertScalarField(appFields["totalOutstandingPaise"], expectNonNull: false, "String");
        AssertScalarField(appFields["asOf"], expectNonNull: false, "DateTime");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Production")]
    public async Task HttpIntrospectionAndLiveSelection_CrossCheckRegisteredBoundary_WithoutEnablingDisabledIntrospection(string? environmentName)
    {
        var (client, _) = CreateDefaultKestrelClient(environmentName);

        using (var introspectionDoc = await PostGraphQLAsync(client, IntrospectionQuery))
        {
            if (introspectionDoc.RootElement.TryGetProperty("data", out var data)
                && data.ValueKind == JsonValueKind.Object
                && data.TryGetProperty("__schema", out var schema)
                && schema.ValueKind == JsonValueKind.Object)
            {
                Assert.False(introspectionDoc.RootElement.TryGetProperty("errors", out _));
                AssertIntrospectionSchemaMatchesBoundary(schema);
            }
            else
            {
                Assert.True(introspectionDoc.RootElement.TryGetProperty("errors", out var errors));
                Assert.NotEmpty(errors.EnumerateArray());
                Assert.False(
                    introspectionDoc.RootElement.TryGetProperty("data", out var errData)
                    && errData.ValueKind == JsonValueKind.Object
                    && errData.TryGetProperty("__schema", out _));
            }
        }

        using var selectionDoc = await PostGraphQLAsync(
            client,
            "{ __typename overview { __typename currency totalOutstandingPaise asOf source } }",
            HttpStatusCode.OK);
        Assert.False(selectionDoc.RootElement.TryGetProperty("errors", out _));
        var rootData = selectionDoc.RootElement.GetProperty("data");
        Assert.Equal("Query", rootData.GetProperty("__typename").GetString());
        var overview = rootData.GetProperty("overview");
        Assert.Equal("Overview", overview.GetProperty("__typename").GetString());
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
    }

    [Theory]
    [InlineData("mutation { overview { currency } }")]
    [InlineData("mutation { deleteOverview }")]
    [InlineData("mutation { previewSources { totalCount } }")]
    [InlineData("mutation { previewUpcomingDue { totalCount } }")]
    [InlineData("mutation { previewActivity { totalCount } }")]
    [InlineData("mutation { validateDebtEntryDraftPreview(label: \"Test\") { isValid } }")]
    [InlineData("mutation { previewPayoffSummary { currency } }")]
    [InlineData("mutation { previewAccountCapabilities { sessionStatus } }")]
    [InlineData("mutation { previewConsentDisclosures { categories { category } } }")]
    [InlineData("subscription { overview { currency } }")]
    [InlineData("subscription { previewSources { totalCount } }")]
    [InlineData("subscription { previewUpcomingDue { totalCount } }")]
    [InlineData("subscription { previewActivity { totalCount } }")]
    [InlineData("subscription { validateDebtEntryDraftPreview(label: \"Test\") { isValid } }")]
    [InlineData("subscription { previewPayoffSummary { currency } }")]
    [InlineData("subscription { previewAccountCapabilities { sessionStatus } }")]
    [InlineData("subscription { previewConsentDisclosures { categories { category } } }")]
    [InlineData("{ debts { id } }")]
    [InlineData("{ auth { token } }")]
    [InlineData("{ otp { sent } }")]
    [InlineData("{ providers { name } }")]
    [InlineData("{ accounts { balance } }")]
    [InlineData("{ overview(userId: \"forged\") { currency } }")]
    [InlineData("{ overview { balancePaise userId } }")]
    [InlineData("{ previewSources(userId: \"forged\") { totalCount } }")]
    [InlineData("{ previewSources { items { bankName } } }")]
    [InlineData("{ previewSourceById { item { id } } }")]
    [InlineData("{ previewSourceById(id: \"fixture-housing-loan\") { provenance { accountNumber } } }")]
    [InlineData("{ previewUpcomingDue(userId: \"forged\") { totalCount } }")]
    [InlineData("{ previewUpcomingDue { payAvailable scheduleAvailable } }")]
    [InlineData("{ previewUpcomingDue { items { bankName } } }")]
    [InlineData("{ previewActivity(userId: \"forged\") { totalCount } }")]
    [InlineData("{ previewActivity { items { accountNumber } } }")]
    [InlineData("{ previewActivity { items { bankName } } }")]
    [InlineData("{ previewAccountCapabilities(userId: \"forged\") { canSignIn } }")]
    [InlineData("{ previewAccountCapabilities { accessToken jwtToken password secretKey } }")]
    [InlineData("{ previewAccountCapabilities { boundaryNotices { accessToken } } }")]
    [InlineData("{ previewConsentDisclosures(userId: \"forged\") { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures(enableTelemetry: true) { categories { category } } }")]
    [InlineData("{ previewConsentDisclosures { accessToken jwtToken password secretKey } }")]
    [InlineData("{ previewConsentDisclosures { boundaryNotices { accessToken } } }")]
    [InlineData("mutation { previewSupportedLocales { defaultLocale } }")]
    [InlineData("mutation { setLocale(locale: \"hi-IN\") { defaultLocale } }")]
    [InlineData("subscription { previewSupportedLocales { defaultLocale } }")]
    [InlineData("{ previewSupportedLocales(userId: \"forged\") { defaultLocale } }")]
    [InlineData("{ previewSupportedLocales(persist: true) { defaultLocale } }")]
    [InlineData("{ previewSupportedLocales { accessToken jwtToken password secretKey } }")]
    [InlineData("mutation { previewSignedOutBoundary { guestModeActive } }")]
    [InlineData("mutation { resetPreviewState { zeroPersistence } }")]
    [InlineData("subscription { previewSignedOutBoundary { guestModeActive } }")]
    [InlineData("{ previewSignedOutBoundary(userId: \"forged\") { guestModeActive } }")]
    [InlineData("{ previewSignedOutBoundary(persist: true) { zeroPersistence } }")]
    [InlineData("{ previewSignedOutBoundary(enableTelemetry: true) { offlineReady } }")]
    [InlineData("{ previewSignedOutBoundary { accessToken jwtToken password secretKey telemetryEnabled } }")]
    [InlineData("{ previewSignedOutBoundary { boundaryNotices { accessToken } } }")]
    [InlineData("mutation { previewPaymentSchedule { totalCount } }")]
    [InlineData("mutation { createPaymentSchedule { totalCount } }")]
    [InlineData("mutation { executePayment { totalCount } }")]
    [InlineData("subscription { previewPaymentSchedule { totalCount } }")]
    [InlineData("{ previewPaymentSchedule(userId: \"forged\") { totalCount } }")]
    [InlineData("{ previewPaymentSchedule(persist: true) { totalCount } }")]
    [InlineData("{ previewPaymentSchedule(bankAccountId: \"forged\") { totalCount } }")]
    [InlineData("{ previewPaymentSchedule { accessToken jwtToken password secretKey } }")]
    [InlineData("{ previewPaymentSchedule { installments { accountNumber bankName } } }")]
    [InlineData("mutation { previewPayoffStrategies { currency } }")]
    [InlineData("mutation { previewInterestSavings { currency } }")]
    [InlineData("subscription { previewPayoffStrategies { currency } }")]
    [InlineData("subscription { previewInterestSavings { currency } }")]
    [InlineData("{ previewPayoffStrategies(userId: \"forged\") { currency } }")]
    [InlineData("{ previewPayoffStrategies(persist: true) { currency } }")]
    [InlineData("{ previewPayoffStrategies(enableTelemetry: true) { currency } }")]
    [InlineData("{ previewPayoffStrategies { accessToken jwtToken password secretKey } }")]
    [InlineData("{ previewInterestSavings(userId: \"forged\") { currency } }")]
    [InlineData("{ previewInterestSavings(persist: true) { currency } }")]
    [InlineData("{ previewInterestSavings(enableTelemetry: true) { currency } }")]
    [InlineData("{ previewInterestSavings { accessToken jwtToken password secretKey } }")]
    [InlineData("mutation { previewDtiReadiness { currency } }")]
    [InlineData("subscription { previewDtiReadiness { currency } }")]
    [InlineData("{ previewDtiReadiness(userId: \"forged\") { currency } }")]
    [InlineData("{ previewDtiReadiness(persist: true) { currency } }")]
    [InlineData("{ previewDtiReadiness(enableTelemetry: true) { currency } }")]
    [InlineData("{ previewDtiReadiness(bankAccountId: \"forged\") { currency } }")]
    [InlineData("{ previewDtiReadiness { accessToken jwtToken password secretKey } }")]
    [InlineData("mutation { previewEmergencyBuffer { currency } }")]
    [InlineData("subscription { previewEmergencyBuffer { currency } }")]
    [InlineData("{ previewEmergencyBuffer(userId: \"forged\") { currency } }")]
    [InlineData("{ previewEmergencyBuffer(persist: true) { currency } }")]
    [InlineData("{ previewEmergencyBuffer(enableTelemetry: true) { currency } }")]
    [InlineData("{ previewEmergencyBuffer(bankAccountId: \"forged\") { currency } }")]
    [InlineData("{ previewEmergencyBuffer { accessToken jwtToken password secretKey } }")]
    public async Task HttpRequests_OutsideAcceptedBoundary_FailValidationWithZeroResolverInvocations(string rejectedQuery)
    {
        var factory = CreateCountingFactory(
            out var overviewService,
            out var previewSourcesService,
            out var previewUpcomingDueService,
            out var previewActivityService,
            out var previewPayoffSummaryService,
            out var previewAccountCapabilitiesService,
            out var previewConsentDisclosuresService,
            out var previewSupportedLocalesService,
            out var previewSignedOutBoundaryService,
            out var previewPaymentScheduleService,
            out var previewPayoffStrategiesService,
            out var previewDtiReadinessService,
            out var previewEmergencyBufferService);
        var client = factory.CreateClient();

        using (var doc = await PostGraphQLAsync(client, rejectedQuery))
        {
            Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
            Assert.NotEmpty(errors.EnumerateArray());
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                Assert.Equal(JsonValueKind.Null, data.ValueKind);
            }
            Assert.Equal(0, overviewService.Invocations);
            Assert.Equal(0, previewSourcesService.Invocations);
            Assert.Equal(0, previewUpcomingDueService.Invocations);
            Assert.Equal(0, previewActivityService.Invocations);
            Assert.Equal(0, previewPayoffSummaryService.Invocations);
            Assert.Equal(0, previewAccountCapabilitiesService.Invocations);
            Assert.Equal(0, previewConsentDisclosuresService.Invocations);
            Assert.Equal(0, previewSupportedLocalesService.Invocations);
            Assert.Equal(0, previewSignedOutBoundaryService.Invocations);
            Assert.Equal(0, previewPaymentScheduleService.Invocations);
            Assert.Equal(0, previewPayoffStrategiesService.Invocations);
            Assert.Equal(0, previewDtiReadinessService.Invocations);
            Assert.Equal(0, previewEmergencyBufferService.Invocations);
        }

        using var healthyDoc = await PostGraphQLAsync(
            client,
            "{ overview { currency totalOutstandingPaise asOf source } previewSources(limit: 1, offset: 0) { totalCount } previewUpcomingDue(limit: 1) { totalCount } previewActivity(limit: 1, offset: 0) { totalCount } validateDebtEntryDraftPreview(label: \"Test Draft\", amountPaise: \"50000\") { isValid formattedAmount } previewPayoffSummary(scenario: \"sample_aggregate\") { currency totalOutstandingPaise formattedTotalOutstanding totalCombinedCount } previewAccountCapabilities { sessionStatus canSignIn authFlowAvailable storageKind pkceReady osSecureStoreReady pendingWiring } previewConsentDisclosures(category: \"analytics\") { categories { category defaultState isNonBlocking storageScope } boundaryNotices { noTelemetryActivated decliningNeverBlocksBrowsing } } previewSupportedLocales(locale: \"en-IN\") { defaultLocale supportedLocales localizedBoundaryCopy { locale } } previewSignedOutBoundary { guestModeActive offlineReady storageKind zeroPersistence resetControlAvailable boundaryNotices { resetNotice offlineReadyNotice } } previewPaymentSchedule(strategy: \"snowball\", extraMonthlyPaymentPaise: \"0\", limit: 3, offset: 0, referenceDate: \"2026-11-18\") { currency strategy extraMonthlyPaymentPaise referenceDate installmentCount totalCount limit offset hasMore totalPrincipalPaise totalInterestPaise totalPaidPaise debtFreeDate isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus } previewPayoffStrategies(extraMonthlyPaymentPaise: \"0\", referenceDate: \"2026-11-18\") { currency referenceDate extraMonthlyPaymentPaise interestDifferencePaise monthsDifference snowball { strategy orderingRule payoffMonths totalInterestPaise } avalanche { strategy orderingRule payoffMonths totalInterestPaise } } previewInterestSavings(extraMonthlyPaymentPaise: \"500000\", strategy: \"avalanche\", referenceDate: \"2026-11-18\") { currency strategy extraMonthlyPaymentPaise baselinePayoffMonths acceleratedPayoffMonths totalInterestSavedPaise monthsSaved } previewDtiReadiness(scenario: \"sample_moderate\") { currency scenario monthlyIncomePaise monthlyObligationsPaise dtiBasisPoints band bandLabel isAvailable unavailableReason isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus } previewEmergencyBuffer(scenario: \"sample_shortfall\", targetMonths: 3) { currency scenario targetMonths liquidReservePaise monthlyEssentialPaise targetBufferPaise shortfallOrSurplusPaise shortfallPaise surplusPaise coverageMonthsTenths bufferStatus statusLabel isAvailable unavailableReason isSynthetic isVerifiedSource isReadOnlyPreview provenanceStatus } }",
            HttpStatusCode.OK);
        Assert.False(healthyDoc.RootElement.TryGetProperty("errors", out _));
        var overview = healthyDoc.RootElement.GetProperty("data").GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
        Assert.Equal(6, healthyDoc.RootElement.GetProperty("data").GetProperty("previewSources").GetProperty("totalCount").GetInt32());
        Assert.Equal(3, healthyDoc.RootElement.GetProperty("data").GetProperty("previewUpcomingDue").GetProperty("totalCount").GetInt32());
        Assert.Equal(4, healthyDoc.RootElement.GetProperty("data").GetProperty("previewActivity").GetProperty("totalCount").GetInt32());
        var draft = healthyDoc.RootElement.GetProperty("data").GetProperty("validateDebtEntryDraftPreview");
        Assert.True(draft.GetProperty("isValid").GetBoolean());
        Assert.Equal("₹500.00", draft.GetProperty("formattedAmount").GetString());
        var payoffSummary = healthyDoc.RootElement.GetProperty("data").GetProperty("previewPayoffSummary");
        Assert.Equal("INR", payoffSummary.GetProperty("currency").GetString());
        Assert.Equal("47000000", payoffSummary.GetProperty("totalOutstandingPaise").GetString());
        Assert.Equal("₹4,70,000.00", payoffSummary.GetProperty("formattedTotalOutstanding").GetString());
        Assert.Equal(5, payoffSummary.GetProperty("totalCombinedCount").GetInt32());
        var accountCapabilities = healthyDoc.RootElement.GetProperty("data").GetProperty("previewAccountCapabilities");
        Assert.Equal("signed_out", accountCapabilities.GetProperty("sessionStatus").GetString());
        Assert.False(accountCapabilities.GetProperty("canSignIn").GetBoolean());
        Assert.False(accountCapabilities.GetProperty("authFlowAvailable").GetBoolean());
        Assert.Equal("memory_only", accountCapabilities.GetProperty("storageKind").GetString());
        Assert.False(accountCapabilities.GetProperty("pkceReady").GetBoolean());
        Assert.False(accountCapabilities.GetProperty("osSecureStoreReady").GetBoolean());
        Assert.True(accountCapabilities.GetProperty("pendingWiring").GetBoolean());
        var consentDisclosures = healthyDoc.RootElement.GetProperty("data").GetProperty("previewConsentDisclosures");
        var consentCategory = Assert.Single(consentDisclosures.GetProperty("categories").EnumerateArray());
        Assert.Equal("analytics", consentCategory.GetProperty("category").GetString());
        Assert.False(consentCategory.GetProperty("defaultState").GetBoolean());
        Assert.True(consentCategory.GetProperty("isNonBlocking").GetBoolean());
        Assert.Equal("memory_only", consentCategory.GetProperty("storageScope").GetString());
        var supportedLocales = healthyDoc.RootElement.GetProperty("data").GetProperty("previewSupportedLocales");
        Assert.Equal("en-IN", supportedLocales.GetProperty("defaultLocale").GetString());
        Assert.Equal(3, supportedLocales.GetProperty("supportedLocales").GetArrayLength());
        var localeCopy = Assert.Single(supportedLocales.GetProperty("localizedBoundaryCopy").EnumerateArray());
        Assert.Equal("en-IN", localeCopy.GetProperty("locale").GetString());
        var signedOutBoundary = healthyDoc.RootElement.GetProperty("data").GetProperty("previewSignedOutBoundary");
        Assert.True(signedOutBoundary.GetProperty("guestModeActive").GetBoolean());
        Assert.True(signedOutBoundary.GetProperty("offlineReady").GetBoolean());
        Assert.Equal("memory_only", signedOutBoundary.GetProperty("storageKind").GetString());
        Assert.True(signedOutBoundary.GetProperty("zeroPersistence").GetBoolean());
        Assert.True(signedOutBoundary.GetProperty("resetControlAvailable").GetBoolean());
        Assert.Equal(1, overviewService.Invocations);
        Assert.Equal(1, previewSourcesService.Invocations);
        Assert.Equal(1, previewUpcomingDueService.Invocations);
        Assert.Equal(1, previewActivityService.Invocations);
        Assert.Equal(1, previewPayoffSummaryService.Invocations);
        Assert.Equal(1, previewAccountCapabilitiesService.Invocations);
        Assert.Equal(1, previewConsentDisclosuresService.Invocations);
        Assert.Equal(1, previewSupportedLocalesService.Invocations);
        Assert.Equal(1, previewSignedOutBoundaryService.Invocations);
        var paymentSchedule = healthyDoc.RootElement.GetProperty("data").GetProperty("previewPaymentSchedule");
        Assert.Equal("INR", paymentSchedule.GetProperty("currency").GetString());
        Assert.Equal("snowball", paymentSchedule.GetProperty("strategy").GetString());
        Assert.Equal(3, paymentSchedule.GetProperty("installmentCount").GetInt32());
        Assert.Equal(17, paymentSchedule.GetProperty("totalCount").GetInt32());
        Assert.Equal("14000000", paymentSchedule.GetProperty("totalPrincipalPaise").GetString());
        Assert.Equal("2981930", paymentSchedule.GetProperty("totalInterestPaise").GetString());
        Assert.Equal("16981930", paymentSchedule.GetProperty("totalPaidPaise").GetString());
        Assert.Equal("2028-04-05", paymentSchedule.GetProperty("debtFreeDate").GetString());
        Assert.True(paymentSchedule.GetProperty("isSynthetic").GetBoolean());
        Assert.False(paymentSchedule.GetProperty("isVerifiedSource").GetBoolean());
        Assert.True(paymentSchedule.GetProperty("isReadOnlyPreview").GetBoolean());
        Assert.Equal(1, previewPaymentScheduleService.Invocations);
        var payoffStrategies = healthyDoc.RootElement.GetProperty("data").GetProperty("previewPayoffStrategies");
        Assert.Equal("INR", payoffStrategies.GetProperty("currency").GetString());
        Assert.Equal("18237", payoffStrategies.GetProperty("interestDifferencePaise").GetString());
        Assert.Equal("2981930", payoffStrategies.GetProperty("snowball").GetProperty("totalInterestPaise").GetString());
        Assert.Equal("2963693", payoffStrategies.GetProperty("avalanche").GetProperty("totalInterestPaise").GetString());
        var interestSavings = healthyDoc.RootElement.GetProperty("data").GetProperty("previewInterestSavings");
        Assert.Equal("INR", interestSavings.GetProperty("currency").GetString());
        Assert.Equal("avalanche", interestSavings.GetProperty("strategy").GetString());
        Assert.Equal("1523954", interestSavings.GetProperty("totalInterestSavedPaise").GetString());
        Assert.Equal(6, interestSavings.GetProperty("monthsSaved").GetInt32());
        Assert.Equal(2, previewPayoffStrategiesService.Invocations);
        var dtiReadiness = healthyDoc.RootElement.GetProperty("data").GetProperty("previewDtiReadiness");
        Assert.Equal("INR", dtiReadiness.GetProperty("currency").GetString());
        Assert.Equal("sample_moderate", dtiReadiness.GetProperty("scenario").GetString());
        Assert.Equal("10000000", dtiReadiness.GetProperty("monthlyIncomePaise").GetString());
        Assert.Equal("4000000", dtiReadiness.GetProperty("monthlyObligationsPaise").GetString());
        Assert.Equal(4000, dtiReadiness.GetProperty("dtiBasisPoints").GetInt32());
        Assert.Equal("moderate", dtiReadiness.GetProperty("band").GetString());
        Assert.True(dtiReadiness.GetProperty("isAvailable").GetBoolean());
        Assert.Equal(1, previewDtiReadinessService.Invocations);
        var emergencyBuffer = healthyDoc.RootElement.GetProperty("data").GetProperty("previewEmergencyBuffer");
        Assert.Equal("INR", emergencyBuffer.GetProperty("currency").GetString());
        Assert.Equal("sample_shortfall", emergencyBuffer.GetProperty("scenario").GetString());
        Assert.Equal(3, emergencyBuffer.GetProperty("targetMonths").GetInt32());
        Assert.Equal("4500000", emergencyBuffer.GetProperty("liquidReservePaise").GetString());
        Assert.Equal("3000000", emergencyBuffer.GetProperty("monthlyEssentialPaise").GetString());
        Assert.Equal("9000000", emergencyBuffer.GetProperty("targetBufferPaise").GetString());
        Assert.Equal("4500000", emergencyBuffer.GetProperty("shortfallPaise").GetString());
        Assert.Equal("0", emergencyBuffer.GetProperty("surplusPaise").GetString());
        Assert.Equal(15, emergencyBuffer.GetProperty("coverageMonthsTenths").GetInt32());
        Assert.Equal("shortfall", emergencyBuffer.GetProperty("bufferStatus").GetString());
        Assert.True(emergencyBuffer.GetProperty("isAvailable").GetBoolean());
        Assert.Equal(1, previewEmergencyBufferService.Invocations);
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
    }
}
