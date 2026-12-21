namespace DebtFree.Domain;

public static class PreviewContractConstants
{
    public const string DefaultCurrency = "INR";
    public const string PaisePattern = "^(0|[1-9][0-9]{0,17})$";
    public const string MaxValuePaise = "999999999999999999";

    public const int MinLimit = 1;
    public const int MaxLimit = 50;
    public const int DefaultLimit = 20;

    public const int MinOffset = 0;
    public const int MaxOffset = 1000;
    public const int DefaultOffset = 0;

    public const int MinCalendarYear = 1900;
    public const int MaxCalendarYear = 2100;
    public const string CalendarDatePattern = @"^\d{4}-\d{2}-\d{2}$";
    public const string DefaultReferenceDate = "2026-11-18";

    public const int MinIdentifierLength = 1;
    public const int MaxIdentifierLength = 64;
    public const string IdentifierPattern = "^[A-Za-z0-9_-]{1,64}$";
    public const string SyntheticIdPrefix = "sample-ref:";

    public const string SortNewestFirst = "newest_first";
    public const string SortOldestFirst = "oldest_first";
    public const string DefaultSortOrder = SortNewestFirst;

    public const string DefaultUpcomingDueScenario = "sample_list";
    public const string DefaultActivityScenario = "sample_timeline";

    public const string OverviewSourceUnavailable = "unavailable";
    public const string OverviewSourceManual = "manual";
    public const string OverviewSourceVerified = "verified_source";

    public const string VerificationStatusNotBankVerified = "Not bank-verified";
    public const string ProvenanceStatusSyntheticPreview = "synthetic_preview";
    public const string ProvenanceStatusUnavailable = "unavailable";
    public const string RedactionPlaceholder = "[redacted-private-field]";

    public static readonly IReadOnlyList<string> AllowedSortOrders =
    [
        SortNewestFirst,
        SortOldestFirst
    ];

    public static readonly IReadOnlyList<string> AllowedUpcomingDueScenarios =
    [
        "sample_list",
        "missing_only",
        "invalid_fallback",
        "sample_empty",
        "overdue_boundary"
    ];

    public static readonly IReadOnlyList<string> AllowedActivityScenarios =
    [
        "sample_timeline",
        "missing_dates",
        "sample_empty"
    ];

    public static readonly IReadOnlyList<string> AllowedActivityActionKinds =
    [
        "draft_created",
        "draft_updated",
        "draft_discarded",
        "draft_restored",
        "source_preview_loaded",
        "source_preview_removed",
        "source_preview_reset"
    ];

    public static readonly IReadOnlyList<string> AllowedActivityRawInputKeys =
    [
        "id",
        "actionKind",
        "label",
        "detail",
        "fixtureTimestamp",
        "amountPaise",
        "sourceProvenance",
        "isSample"
    ];

    public static readonly IReadOnlyList<string> AllowedOverviewSources =
    [
        OverviewSourceUnavailable,
        OverviewSourceManual,
        OverviewSourceVerified
    ];

    public static readonly IReadOnlyList<string> AllowedPreviewOverviewSources =
    [
        OverviewSourceUnavailable,
        OverviewSourceManual
    ];

    public static readonly IReadOnlyList<string> AllowedProvenanceStatuses =
    [
        ProvenanceStatusSyntheticPreview,
        ProvenanceStatusUnavailable
    ];

    public static readonly IReadOnlyList<string> ForbiddenBankBrands =
    [
        "hdfc",
        "sbi",
        "state bank of india",
        "icici",
        "axis bank",
        "kotak",
        "punjab national bank",
        "bank of baroda",
        "citibank",
        "citi",
        "chase",
        "barclays",
        "hsbc",
        "wells fargo"
    ];

    public static readonly IReadOnlyList<string> ForbiddenCredentialTokens =
    [
        "jwt_token",
        "access_token",
        "bearer ",
        "password",
        "secret_key"
    ];
}

public sealed record PreviewSourceItem(
    string Id,
    string Name,
    string Category,
    string Currency,
    string? OutstandingPaise,
    string? MinimumDuePaise,
    string? AsOfDate,
    string StatusText,
    string InterestRateLabel,
    string BoundaryNote,
    string Details,
    bool IsSample,
    string SampleLabel,
    string SampleDisplayName,
    bool IsVerifiedSource,
    string VerificationStatus,
    string ProvenanceStatus,
    bool IsSynthetic);

public sealed record PreviewSourcePage(
    IReadOnlyList<PreviewSourceItem> Items,
    int TotalCount,
    int Limit,
    int Offset,
    bool HasMore,
    string StatusSlug,
    string DisplayStatus,
    string CoverageNotice,
    bool CountInferred,
    bool IsSynthetic,
    bool IsReadOnlyPreview);

public sealed record PreviewSourceProvenance(
    string FixtureId,
    string SourcePurpose,
    string? AsOfDate,
    string AsOfDisplay,
    IReadOnlyList<string> Limitations,
    bool IsVerifiedSource,
    string VerificationStatus,
    string ProvenanceStatus,
    Overview AmountOverview);

public sealed record PreviewSourceDetail(
    PreviewSourceItem Item,
    PreviewSourceProvenance Provenance,
    bool IsSynthetic,
    bool IsReadOnlyPreview);

public sealed record PreviewUpcomingDueItem(
    string Id,
    string Label,
    string Category,
    string Currency,
    string? DueDate,
    string DueDateDisplay,
    bool IsDateUnknown,
    string TemporalStatus,
    bool IsOverdue,
    int? DaysPastReference,
    string PastDueContextLabel,
    string DueStatusLabel,
    string AccessibleSummary,
    string? AmountPaise,
    string AmountDisplay,
    bool IsAmountUnknown,
    bool IsSynthetic,
    string ReadOnlyNotice);

public sealed record PreviewUpcomingDueResult(
    bool IsPreviewMode,
    string Scenario,
    string DueStateKind,
    string FoundationStatus,
    string StatusLabel,
    string StateBadge,
    string StateExplanation,
    string AccessibleStateCopy,
    string ReferenceDate,
    string ReferenceDateDisplay,
    IReadOnlyList<PreviewUpcomingDueItem> Items,
    int TotalCount,
    bool HasMore,
    int KnownDateCount,
    int UnknownCount,
    int OverdueCount,
    bool IsSynthetic,
    bool IsReadOnlyPreview,
    string ActionsUnavailableNotice);

public sealed record PreviewActivityItem(
    string Id,
    string SyntheticId,
    string SampleBadge,
    string ActionKind,
    string ActionKindLabel,
    string Label,
    string Detail,
    DateTimeOffset? FixtureTimestamp,
    string TimestampDisplay,
    bool IsTimestampUnknown,
    string DateStatusLabel,
    string Currency,
    string? AmountPaise,
    string MonetaryLabel,
    bool IsAmountUnknown,
    string ProvenanceLabel,
    string BoundaryNotice,
    string AccessibleSummary,
    bool IsSynthetic,
    bool IsNonTransactional);

public sealed record PreviewActivityPage(
    string Scenario,
    string SortOrder,
    string TimelineStateKind,
    string FoundationStatus,
    string StatusLabel,
    string StateBadge,
    string StateExplanation,
    string AccessibleStateCopy,
    IReadOnlyList<PreviewActivityItem> Items,
    int TotalCount,
    int Limit,
    int Offset,
    bool HasMore,
    int DatedCount,
    int UnknownDateCount,
    bool IsSynthetic,
    bool IsReadOnlyPreview,
    string ReadOnlyNotice);

public sealed record PreviewPaginationQuery(int Limit, int Offset);

public sealed record PreviewUpcomingDueQuery(int Limit, string ReferenceDate, string Scenario);

public sealed record PreviewActivityQuery(int Limit, int Offset, string SortOrder, string Scenario);

public sealed record PreviewValidationError(string Code, string Message, string Field);

public sealed record PreviewValidationResult<T>(
    bool IsValid,
    T? Value,
    PreviewValidationError? Error)
{
    public static PreviewValidationResult<T> Success(T value) => new(true, value, null);

    public static PreviewValidationResult<T> Failure(string code, string message, string field) =>
        new(false, default, new PreviewValidationError(code, message, field));
}
