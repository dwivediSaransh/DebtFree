namespace DebtFree.Infrastructure;

using System.Globalization;
using System.Text;
using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving bounded synthetic activity timeline preview items.
/// No database, live accounts, payment processors, collections, or external providers are accessed.
/// </summary>
public sealed class SyntheticPreviewActivityRead : IPreviewActivityRead
{
    private const string SampleBadgeText = "Sample";
    private const string UnknownValueText = "Not available";

    private const string UnknownDateStatusLabel =
        "Date status: Unknown (Not available) · Missing date never becomes today";

    private const string SampleDateStatusLabel =
        "Sample fixture timestamp · Not bank-verified";

    private const string EventBoundaryNotice =
        "Sample provenance only · Local draft/source preview action · Not a live payment, collection, or account activity";

    private const string TimelineReadOnlyNotice =
        "Local memory-only preview timeline. Every event and monetary amount is a synthetic sample fixture; never a live payment, collection, or account transaction.";

    private const string SampleEventsStateBadge =
        "Sample activity timeline · Local preview only";

    private const string SampleEventsExplanation =
        "Synthetic sample draft and source preview events ordered strictly by fixture timestamp with unknown dates placed last. Never live payments, collections, or account activity.";

    private const string SampleEventsAccessibleCopy =
        "Activity timeline status: Synthetic sample draft and source preview events ordered by fixture timestamp. Not live payments, collections, or account activity.";

    private const string UnknownDatesStateBadge =
        "Sample events · Missing dates stay unknown";

    private const string UnknownDatesExplanation =
        "Sample entries with missing or invalid fixture timestamps stay Not available (Unknown) and never default to today.";

    private const string UnknownDatesAccessibleCopy =
        "Activity timeline status: Sample preview events with missing or invalid fixture timestamps kept as Not available (Unknown).";

    private const string SampleEmptyStateBadge =
        "Explicit sample empty · 0 sample events";

    private const string SampleEmptyExplanation =
        "This local sample fixture explicitly defines zero sample preview events. Preview fixture only — never a connected account history or cleared-obligation claim.";

    private const string SampleEmptyAccessibleCopy =
        "Activity timeline status: Explicit empty sample fixture. Zero sample preview events in this local scenario.";

    private static readonly string[] MonthNames =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    private static readonly IReadOnlyDictionary<string, string> ActionKindLabels =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["draft_created"] = "Sample · Local draft preview created",
            ["draft_updated"] = "Sample · Local draft preview edited",
            ["draft_discarded"] = "Sample · Local draft preview discarded",
            ["draft_restored"] = "Sample · Local draft preview restored",
            ["source_preview_loaded"] = "Sample · Source preview fixture loaded",
            ["source_preview_removed"] = "Sample · Source preview fixture removed",
            ["source_preview_reset"] = "Sample · Source preview fixtures reset"
        };

    /// <summary>
    /// Seeded sample fixture events deliberately listed out of timestamp order
    /// to prove output strictly sorts by fixtureTimestamp and places missing dates last.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> DefaultRawScenarios =
        new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
        {
            ["sample_timeline"] =
            [
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-sample-draft-edit",
                    ["actionKind"] = "draft_updated",
                    ["label"] = "Edited local draft: Simulated Personal Loan Draft",
                    ["detail"] = "Updated local memory-only draft figure in preview editor.",
                    ["fixtureTimestamp"] = "2026-10-15T11:00:00.000Z",
                    ["amountPaise"] = "1850000",
                    ["sourceProvenance"] = "Local draft preview action · In-memory fixture only",
                    ["isSample"] = true
                },
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-sample-missing-date",
                    ["actionKind"] = "draft_created",
                    ["label"] = "Added local draft without timestamp: Unscheduled Draft Fixture",
                    ["detail"] = "Local draft fixture recorded without a fixture timestamp.",
                    ["fixtureTimestamp"] = null,
                    ["amountPaise"] = null,
                    ["sourceProvenance"] = "Local draft preview action · Missing fixture timestamp",
                    ["isSample"] = true
                },
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-sample-source-loaded",
                    ["actionKind"] = "source_preview_loaded",
                    ["label"] = "Loaded sample source preview: Simulated Housing Loan (Fixture)",
                    ["detail"] = "Inspected local synthetic source fixture in preview mode.",
                    ["fixtureTimestamp"] = "2026-10-18T14:30:00.000Z",
                    ["amountPaise"] = "1200000",
                    ["sourceProvenance"] = "Source preview fixture · Not bank-verified · No account sync",
                    ["isSample"] = true
                },
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-sample-source-settled-zero",
                    ["actionKind"] = "source_preview_loaded",
                    ["label"] = "Inspected settled source preview: Simulated Paid-off Loan (Fixture)",
                    ["detail"] = "Previewed explicit ₹0.00 synthetic settled fixture.",
                    ["fixtureTimestamp"] = "2026-10-12T09:15:00.000Z",
                    ["amountPaise"] = "0",
                    ["sourceProvenance"] = "Source preview fixture · Explicit sample zero fixture",
                    ["isSample"] = true
                }
            ],
            ["missing_dates"] =
            [
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-missing-null-ts",
                    ["actionKind"] = "draft_created",
                    ["label"] = "Local draft preview with null timestamp",
                    ["detail"] = "Missing timestamp stays Not available and never becomes today.",
                    ["fixtureTimestamp"] = null,
                    ["amountPaise"] = "150000",
                    ["sourceProvenance"] = "Local draft preview action · Null timestamp fixture",
                    ["isSample"] = true
                },
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-missing-blank-ts",
                    ["actionKind"] = "source_preview_removed",
                    ["label"] = "Source preview removal with blank timestamp",
                    ["detail"] = "Empty timestamp string stays Not available.",
                    ["fixtureTimestamp"] = "   ",
                    ["amountPaise"] = null,
                    ["sourceProvenance"] = "Source preview action · Blank timestamp fixture",
                    ["isSample"] = true
                },
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["id"] = "activity-invalid-calendar-ts",
                    ["actionKind"] = "draft_updated",
                    ["label"] = "Local draft edit with invalid calendar timestamp",
                    ["detail"] = "Impossible calendar date (2026-02-30) stays Not available.",
                    ["fixtureTimestamp"] = "2026-02-30T10:00:00.000Z",
                    ["amountPaise"] = "500000",
                    ["sourceProvenance"] = "Local draft preview action · Invalid calendar date fallback",
                    ["isSample"] = true
                }
            ],
            ["sample_empty"] = Array.Empty<IReadOnlyDictionary<string, object?>>()
        };

    private readonly IReadOnlyDictionary<string, IReadOnlyList<PreviewActivityItem>> _scenarios;

    public SyntheticPreviewActivityRead()
        : this(DefaultRawScenarios)
    {
    }

    public static SyntheticPreviewActivityRead CreateFromRawScenarios(
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> rawScenarios) =>
        new(rawScenarios);

    private SyntheticPreviewActivityRead(
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> rawScenarios)
    {
        ArgumentNullException.ThrowIfNull(rawScenarios);

        foreach (var key in rawScenarios.Keys)
        {
            var scenarioValidation = PreviewQueryValidation.ValidateActivityScenario(key, nameof(rawScenarios));
            if (!scenarioValidation.IsValid)
            {
                throw new ArgumentException(scenarioValidation.Error!.Message, nameof(rawScenarios));
            }
        }

        var normalized = new Dictionary<string, IReadOnlyList<PreviewActivityItem>>(StringComparer.Ordinal);
        foreach (var allowedScenario in PreviewContractConstants.AllowedActivityScenarios)
        {
            if (rawScenarios.TryGetValue(allowedScenario, out var rawItems) && rawItems is not null)
            {
                var list = new List<PreviewActivityItem>(rawItems.Count);
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < rawItems.Count; i++)
                {
                    var item = NormalizeRawEvent(rawItems[i], i);
                    if (!seenIds.Add(item.Id))
                    {
                        throw new ArgumentException(
                            $"Duplicate synthetic activity id '{item.Id}' in scenario '{allowedScenario}'.",
                            nameof(rawScenarios));
                    }
                    list.Add(item);
                }
                normalized[allowedScenario] = Array.AsReadOnly(list.ToArray());
            }
            else
            {
                normalized[allowedScenario] = Array.Empty<PreviewActivityItem>();
            }
        }

        _scenarios = normalized;
    }

    public PreviewValidationResult<PreviewActivityPage> GetPreviewActivity(
        int? limit = null,
        int? offset = null,
        string? sortOrder = null,
        string? scenario = null)
    {
        var queryValidation = PreviewQueryValidation.ValidateActivityQuery(limit, offset, sortOrder, scenario);
        if (!queryValidation.IsValid)
        {
            return PreviewValidationResult<PreviewActivityPage>.Failure(
                queryValidation.Error!.Code,
                queryValidation.Error.Message,
                queryValidation.Error.Field);
        }

        var validated = queryValidation.Value!;
        var scenarioItems = _scenarios[validated.Scenario];

        if (string.Equals(validated.Scenario, "sample_empty", StringComparison.Ordinal) || scenarioItems.Count == 0)
        {
            return PreviewValidationResult<PreviewActivityPage>.Success(
                new PreviewActivityPage(
                    Scenario: validated.Scenario,
                    SortOrder: validated.SortOrder,
                    TimelineStateKind: "sample_empty",
                    FoundationStatus: "empty",
                    StatusLabel: "Sample preview · No sample events (0 entries)",
                    StateBadge: SampleEmptyStateBadge,
                    StateExplanation: SampleEmptyExplanation,
                    AccessibleStateCopy: SampleEmptyAccessibleCopy,
                    Items: Array.Empty<PreviewActivityItem>(),
                    TotalCount: 0,
                    Limit: validated.Limit,
                    Offset: validated.Offset,
                    HasMore: false,
                    DatedCount: 0,
                    UnknownDateCount: 0,
                    IsSynthetic: true,
                    IsReadOnlyPreview: true,
                    ReadOnlyNotice: TimelineReadOnlyNotice));
        }

        var sortedResult = PreviewQueryValidation.SortActivityItems(scenarioItems, validated.SortOrder);
        if (!sortedResult.IsValid)
        {
            return PreviewValidationResult<PreviewActivityPage>.Failure(
                sortedResult.Error!.Code,
                sortedResult.Error.Message,
                sortedResult.Error.Field);
        }

        var sortedItems = sortedResult.Value!;
        var totalCount = sortedItems.Count;
        var datedCount = sortedItems.Count(item => !item.IsTimestampUnknown);
        var unknownDateCount = totalCount - datedCount;

        var pagedItems = sortedItems
            .Skip(validated.Offset)
            .Take(validated.Limit)
            .ToArray();
        var hasMore = validated.Offset + pagedItems.Length < totalCount;

        var isUnknownDatesScenario = string.Equals(validated.Scenario, "missing_dates", StringComparison.Ordinal)
            || datedCount == 0;

        var timelineStateKind = isUnknownDatesScenario ? "unknown_dates" : "sample_events";
        var foundationStatus = isUnknownDatesScenario ? "unavailable" : "stale";
        var statusLabel = isUnknownDatesScenario
            ? $"Sample preview ({totalCount} synthetic {(totalCount == 1 ? "event" : "events")} · timestamps unknown)"
            : $"Sample preview ({totalCount} synthetic {(totalCount == 1 ? "event" : "events")})";
        var stateBadge = isUnknownDatesScenario ? UnknownDatesStateBadge : SampleEventsStateBadge;
        var stateExplanation = isUnknownDatesScenario ? UnknownDatesExplanation : SampleEventsExplanation;
        var accessibleStateCopy = isUnknownDatesScenario ? UnknownDatesAccessibleCopy : SampleEventsAccessibleCopy;

        return PreviewValidationResult<PreviewActivityPage>.Success(
            new PreviewActivityPage(
                Scenario: validated.Scenario,
                SortOrder: validated.SortOrder,
                TimelineStateKind: timelineStateKind,
                FoundationStatus: foundationStatus,
                StatusLabel: statusLabel,
                StateBadge: stateBadge,
                StateExplanation: stateExplanation,
                AccessibleStateCopy: accessibleStateCopy,
                Items: Array.AsReadOnly(pagedItems),
                TotalCount: totalCount,
                Limit: validated.Limit,
                Offset: validated.Offset,
                HasMore: hasMore,
                DatedCount: datedCount,
                UnknownDateCount: unknownDateCount,
                IsSynthetic: true,
                IsReadOnlyPreview: true,
                ReadOnlyNotice: TimelineReadOnlyNotice));
    }

    private static PreviewActivityItem NormalizeRawEvent(
        IReadOnlyDictionary<string, object?>? raw,
        int fallbackIndex)
    {
        var allowlisted = PreviewQueryValidation.FilterAllowlistedActivityKeys(raw);

        var rawId = ReadOptionalString(allowlisted, "id");
        var id = SanitizeSyntheticActivityId(rawId, fallbackIndex);
        var syntheticId = $"{PreviewContractConstants.SyntheticIdPrefix}{id}";

        var rawActionKind = ReadOptionalString(allowlisted, "actionKind");
        var actionKindValidation = PreviewQueryValidation.ValidateActivityActionKind(rawActionKind);
        var actionKind = actionKindValidation.IsValid ? actionKindValidation.Value! : "draft_created";
        var actionKindLabel = ActionKindLabels[actionKind];

        var rawLabel = ReadOptionalString(allowlisted, "label");
        var sanitizedLabel = SanitizeNeutralText(rawLabel, actionKindLabel, "label");
        var label = sanitizedLabel.StartsWith("Sample", StringComparison.OrdinalIgnoreCase)
            ? sanitizedLabel
            : $"Sample · {sanitizedLabel}";

        var rawDetail = ReadOptionalString(allowlisted, "detail");
        var detail = SanitizeNeutralText(rawDetail, "Local synthetic preview action only.", "detail");

        var rawTimestamp = ReadOptionalString(allowlisted, "fixtureTimestamp");
        var parsedTimestamp = PreviewQueryValidation.TryParseSafeFixtureTimestamp(rawTimestamp);
        var isTimestampUnknown = parsedTimestamp is null;
        var timestampDisplay = parsedTimestamp is null
            ? UnknownValueText
            : FormatFixtureTimestamp(parsedTimestamp.Value, rawTimestamp!);
        var dateStatusLabel = isTimestampUnknown ? UnknownDateStatusLabel : SampleDateStatusLabel;

        var rawAmount = ReadOptionalString(allowlisted, "amountPaise");
        var normalizedAmount = PreviewQueryValidation.NormalizeOptionalPaiseOrNull(rawAmount?.Trim());
        var isAmountUnknown = normalizedAmount is null;
        var amountDisplay = FormatInrPaise(normalizedAmount);
        var monetaryLabel = $"Sample amount: {amountDisplay}";

        var rawProvenance = ReadOptionalString(allowlisted, "sourceProvenance");
        var sanitizedProvenance = SanitizeNeutralText(
            rawProvenance,
            "App-owned synthetic fixture · Local memory-only preview",
            "sourceProvenance");
        var provenanceLabel = sanitizedProvenance.StartsWith("Sample provenance:", StringComparison.OrdinalIgnoreCase)
            ? sanitizedProvenance
            : $"Sample provenance: {sanitizedProvenance}";

        var accessibleSummary =
            $"{label}. {actionKindLabel}. Synthetic identifier: {syntheticId}. Fixture timestamp: {timestampDisplay}. {dateStatusLabel}. {monetaryLabel}. {provenanceLabel}. {EventBoundaryNotice}.";

        return new PreviewActivityItem(
            Id: id,
            SyntheticId: syntheticId,
            SampleBadge: SampleBadgeText,
            ActionKind: actionKind,
            ActionKindLabel: actionKindLabel,
            Label: label,
            Detail: detail,
            FixtureTimestamp: parsedTimestamp,
            TimestampDisplay: timestampDisplay,
            IsTimestampUnknown: isTimestampUnknown,
            DateStatusLabel: dateStatusLabel,
            Currency: PreviewContractConstants.DefaultCurrency,
            AmountPaise: normalizedAmount,
            MonetaryLabel: monetaryLabel,
            IsAmountUnknown: isAmountUnknown,
            ProvenanceLabel: provenanceLabel,
            BoundaryNotice: EventBoundaryNotice,
            AccessibleSummary: accessibleSummary,
            IsSynthetic: true,
            IsNonTransactional: true);
    }

    private static string? ReadOptionalString(IReadOnlyDictionary<string, object?> map, string key) =>
        map.TryGetValue(key, out var value) ? value as string : null;

    private static string SanitizeSyntheticActivityId(string? rawId, int fallbackIndex)
    {
        if (!string.IsNullOrWhiteSpace(rawId))
        {
            var trimmed = rawId.Trim();
            if (PreviewQueryValidation.ValidateIdentifier(trimmed).IsValid)
            {
                return trimmed;
            }

            return $"sample-item-{ShortSyntheticHash(trimmed)}";
        }

        return $"sample-item-{fallbackIndex}";
    }

    private static string ShortSyntheticHash(string input)
    {
        uint hash = 0x811c9dc5;
        foreach (var ch in input)
        {
            hash ^= ch;
            hash = unchecked(hash * 0x01000193);
        }

        return hash.ToString("x8", CultureInfo.InvariantCulture);
    }

    private static string SanitizeNeutralText(string? raw, string fallback, string fieldName)
    {
        var redacted = PreviewQueryValidation.RedactPrivateText(raw, fallback);
        var neutrality = PreviewQueryValidation.ValidateProviderNeutrality(redacted, fieldName);
        if (!neutrality.IsValid)
        {
            throw new ArgumentException(neutrality.Error!.Message, fieldName);
        }

        return neutrality.Value!;
    }

    private static string FormatFixtureTimestamp(DateTimeOffset timestamp, string raw)
    {
        var utc = timestamp.UtcDateTime;
        var hasTime = raw.Contains('T', StringComparison.Ordinal);
        if (!hasTime)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"{utc.Day:00} {MonthNames[utc.Month - 1]} {utc.Year:0000}");
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{utc.Day:00} {MonthNames[utc.Month - 1]} {utc.Year:0000} · {utc.Hour:00}:{utc.Minute:00} UTC");
    }

    private static string FormatInrPaise(string? paise)
    {
        if (paise is null)
        {
            return UnknownValueText;
        }

        var value = ulong.Parse(paise, NumberStyles.None, CultureInfo.InvariantCulture);
        var rupees = (value / 100UL).ToString(CultureInfo.InvariantCulture);
        var remainder = (value % 100UL).ToString("00", CultureInfo.InvariantCulture);

        if (rupees.Length <= 3)
        {
            return $"₹{rupees}.{remainder}";
        }

        var lastThree = rupees[^3..];
        var prefix = rupees[..^3];
        var sb = new StringBuilder(rupees.Length + (rupees.Length / 2) + 4);
        sb.Append('₹');

        var firstGroupLength = prefix.Length % 2 == 0 ? 2 : 1;
        sb.Append(prefix.AsSpan(0, firstGroupLength));
        for (var i = firstGroupLength; i < prefix.Length; i += 2)
        {
            sb.Append(',');
            sb.Append(prefix.AsSpan(i, 2));
        }

        sb.Append(',');
        sb.Append(lastThree);
        sb.Append('.');
        sb.Append(remainder);
        return sb.ToString();
    }
}
