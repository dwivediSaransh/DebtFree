namespace DebtFree.Infrastructure;

using System.Globalization;
using System.Text;
using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Seed definition for constructing immutable synthetic upcoming-due preview fixtures.
/// </summary>
public sealed record SyntheticPreviewUpcomingDueSeed(
    string Id,
    string Label,
    string Category,
    string Currency,
    string? DueDate,
    string? AmountPaise);

/// <summary>
/// Immutable in-memory repository serving bounded synthetic upcoming-due preview items.
/// No database, live accounts, payment processors, reminders, or external providers are accessed.
/// </summary>
public sealed class SyntheticPreviewUpcomingDueRead : IPreviewUpcomingDueRead
{
    private const string UnknownValueText = "Not available";

    private const string ItemReadOnlyNotice =
        "Local synthetic preview only · Not bank-verified · No repayment recommendation or scheduled payment.";

    private const string ActionsUnavailableNoticeText =
        "Informational preview only · No repayment recommendation, bank connection, or scheduled payment. Pay, schedule, and reminder actions are unavailable.";

    private const string UnknownItemStatusBadge =
        "Unknown due date · Status unverified (Not available)";

    private const string SampleItemStatusBadge =
        "Sample fixture due date · Local preview only";

    private const string OverdueItemStatusBadge =
        "Sample · Past due date (Local preview only)";

    private const string DueOnReferenceItemStatusBadge =
        "Sample · Due on sample reference date (Not overdue)";

    private const string SampleEmptyStateBadge =
        "Explicit sample empty · 0 sample due items";

    private const string SampleEmptyExplanation =
        "This local sample fixture explicitly defines zero upcoming due entries. Preview fixture only — not connected account status or obligation clearance. (No sources have been added. Unknown balances are not treated as zero.)";

    private const string SampleEmptyAccessibleCopy =
        "Due information status: Explicit empty sample fixture. Zero sample due entries are listed in this local preview scenario; not connected account status.";

    private const string UnknownScenarioStateBadge =
        "Unknown due dates · Not available";

    private const string UnknownScenarioExplanation =
        "Sample entries are missing valid due dates. Unknown dates remain Not available and do not indicate cleared obligations.";

    private const string UnknownScenarioAccessibleCopy =
        "Due information status: Sample due dates are unknown and remain Not available. Missing or invalid dates do not indicate cleared obligations.";

    private const string SampleScheduledStateBadge =
        "Sample due schedule · Local preview only";

    private const string SampleScheduledExplanation =
        "Missing or invalid due dates and amounts remain unknown (Not available) and are never defaulted to today or a zero balance.";

    private const string SampleScheduledAccessibleCopy =
        "Due information status: Synthetic sample entries loaded with local preview dates and unknown entries separated.";

    private const string OverdueBoundaryStateBadge =
        "Sample past-due boundary · Informational fixture only";

    private const string OverdueBoundaryExplanation =
        "Compares clearly synthetic sample dates against a static sample reference date. Factual preview only: informational dates without charge calculations, prioritization advice, or outbound alerts.";

    private const string OverdueBoundaryAccessibleCopy =
        "Due information status: Synthetic overdue boundary fixture loaded against static sample reference date. Past-due labels are informational only without charge calculations, prioritization advice, or outbound alerts, and unknown dates cannot produce an overdue claim.";

    private static readonly string[] MonthNames =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<SyntheticPreviewUpcomingDueSeed>> DefaultScenarios =
        new Dictionary<string, IReadOnlyList<SyntheticPreviewUpcomingDueSeed>>(StringComparer.Ordinal)
        {
            ["sample_list"] =
            [
                new(
                    Id: "upcoming-housing-sample",
                    Label: "Simulated Housing Loan EMI (Fixture)",
                    Category: "Housing Loan",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-12-05",
                    AmountPaise: "2200000"),
                new(
                    Id: "upcoming-card-sample",
                    Label: "Simulated Revolving Credit Minimum (Fixture)",
                    Category: "Unsecured Credit",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-12-15",
                    AmountPaise: "250000"),
                new(
                    Id: "upcoming-unscheduled-sample",
                    Label: "Simulated Unscheduled Facility (Missing Date & Amount)",
                    Category: "Unscheduled Facility",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: null,
                    AmountPaise: null)
            ],
            ["missing_only"] =
            [
                new(
                    Id: "upcoming-missing-date-sample",
                    Label: "Simulated Missing Date Entry (Fixture)",
                    Category: "Personal Facility",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: null,
                    AmountPaise: "150000"),
                new(
                    Id: "upcoming-missing-amount-sample",
                    Label: "Simulated Missing Amount Entry (Fixture)",
                    Category: "Credit Line",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-12-20",
                    AmountPaise: null),
                new(
                    Id: "upcoming-missing-both-sample",
                    Label: "Simulated Unknown Date & Amount Entry (Fixture)",
                    Category: "Unlinked Facility",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "",
                    AmountPaise: null)
            ],
            ["invalid_fallback"] =
            [
                new(
                    Id: "upcoming-invalid-date-sample",
                    Label: "Simulated Invalid Calendar Date Entry (Fixture)",
                    Category: "Calendar Edge Case",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-02-30",
                    AmountPaise: "500000"),
                new(
                    Id: "upcoming-invalid-amount-sample",
                    Label: "Simulated Invalid Amount Entry (Fixture)",
                    Category: "Money Edge Case",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-12-25",
                    AmountPaise: "-999")
            ],
            ["sample_empty"] = Array.Empty<SyntheticPreviewUpcomingDueSeed>(),
            ["overdue_boundary"] =
            [
                new(
                    Id: "overdue-past-sample",
                    Label: "Simulated Past-Due Installment (Fixture)",
                    Category: "Personal Loan",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-11-10",
                    AmountPaise: "450000"),
                new(
                    Id: "overdue-yesterday-boundary-sample",
                    Label: "Simulated 1-Day Past-Due Boundary (Fixture)",
                    Category: "Utility Facility",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-11-17",
                    AmountPaise: "120000"),
                new(
                    Id: "boundary-due-today-sample",
                    Label: "Simulated Reference-Date Boundary (Fixture)",
                    Category: "Housing Loan",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-11-18",
                    AmountPaise: "300000"),
                new(
                    Id: "boundary-upcoming-sample",
                    Label: "Simulated Next-Day Boundary (Fixture)",
                    Category: "Unsecured Credit",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-11-19",
                    AmountPaise: "180000"),
                new(
                    Id: "boundary-unknown-date-sample",
                    Label: "Simulated Unknown Date Boundary (Fixture)",
                    Category: "Unlinked Facility",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: null,
                    AmountPaise: "250000"),
                new(
                    Id: "boundary-invalid-date-sample",
                    Label: "Simulated Invalid Date Boundary (Fixture)",
                    Category: "Calendar Edge Case",
                    Currency: PreviewContractConstants.DefaultCurrency,
                    DueDate: "2026-02-30",
                    AmountPaise: "100000")
            ]
        };

    private sealed record NormalizedUpcomingDueSeed(
        string Id,
        string Label,
        string Category,
        string Currency,
        DateOnly? DueDate,
        string? DueDateString,
        string DueDateDisplay,
        string? AmountPaise,
        string AmountDisplay);

    private readonly IReadOnlyDictionary<string, IReadOnlyList<NormalizedUpcomingDueSeed>> _scenarios;

    public SyntheticPreviewUpcomingDueRead()
        : this(DefaultScenarios)
    {
    }

    public static SyntheticPreviewUpcomingDueRead CreateFromScenarios(
        IReadOnlyDictionary<string, IReadOnlyList<SyntheticPreviewUpcomingDueSeed>> scenarios) =>
        new(scenarios);

    private SyntheticPreviewUpcomingDueRead(
        IReadOnlyDictionary<string, IReadOnlyList<SyntheticPreviewUpcomingDueSeed>> scenarios)
    {
        ArgumentNullException.ThrowIfNull(scenarios);

        var normalized = new Dictionary<string, IReadOnlyList<NormalizedUpcomingDueSeed>>(StringComparer.Ordinal);
        foreach (var allowedScenario in PreviewContractConstants.AllowedUpcomingDueScenarios)
        {
            if (scenarios.TryGetValue(allowedScenario, out var rawSeeds) && rawSeeds is not null)
            {
                var list = new List<NormalizedUpcomingDueSeed>(rawSeeds.Count);
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var seed in rawSeeds)
                {
                    var item = BuildNormalizedSeed(seed);
                    if (!seenIds.Add(item.Id))
                    {
                        throw new ArgumentException(
                            $"Duplicate synthetic upcoming-due id '{item.Id}' in scenario '{allowedScenario}'.",
                            nameof(scenarios));
                    }
                    list.Add(item);
                }
                normalized[allowedScenario] = Array.AsReadOnly(list.ToArray());
            }
            else
            {
                normalized[allowedScenario] = Array.Empty<NormalizedUpcomingDueSeed>();
            }
        }

        foreach (var key in scenarios.Keys)
        {
            var scenarioValidation = PreviewQueryValidation.ValidateUpcomingDueScenario(key, nameof(scenarios));
            if (!scenarioValidation.IsValid)
            {
                throw new ArgumentException(scenarioValidation.Error!.Message, nameof(scenarios));
            }
        }

        _scenarios = normalized;
    }

    public PreviewValidationResult<PreviewUpcomingDueResult> GetPreviewUpcomingDue(
        int? limit = null,
        string? referenceDate = null,
        string? scenario = null)
    {
        var queryValidation = PreviewQueryValidation.ValidateUpcomingDueQuery(limit, referenceDate, scenario);
        if (!queryValidation.IsValid)
        {
            return PreviewValidationResult<PreviewUpcomingDueResult>.Failure(
                queryValidation.Error!.Code,
                queryValidation.Error.Message,
                queryValidation.Error.Field);
        }

        var validated = queryValidation.Value!;
        var parsedRefDate = PreviewQueryValidation.TryParseSafeCalendarDate(validated.ReferenceDate)!.Value;
        var refDisplay = FormatCalendarDate(parsedRefDate);
        var seeds = _scenarios[validated.Scenario];

        if (string.Equals(validated.Scenario, "sample_empty", StringComparison.Ordinal) || seeds.Count == 0)
        {
            return PreviewValidationResult<PreviewUpcomingDueResult>.Success(
                new PreviewUpcomingDueResult(
                    IsPreviewMode: true,
                    Scenario: validated.Scenario,
                    DueStateKind: "sample_empty",
                    FoundationStatus: "empty",
                    StatusLabel: "Sample preview · No sample due (0 entries)",
                    StateBadge: SampleEmptyStateBadge,
                    StateExplanation: SampleEmptyExplanation,
                    AccessibleStateCopy: SampleEmptyAccessibleCopy,
                    ReferenceDate: validated.ReferenceDate,
                    ReferenceDateDisplay: refDisplay,
                    Items: Array.Empty<PreviewUpcomingDueItem>(),
                    TotalCount: 0,
                    HasMore: false,
                    KnownDateCount: 0,
                    UnknownCount: 0,
                    OverdueCount: 0,
                    IsSynthetic: true,
                    IsReadOnlyPreview: true,
                    ActionsUnavailableNotice: ActionsUnavailableNoticeText));
        }

        var evaluated = new List<PreviewUpcomingDueItem>(seeds.Count);
        foreach (var seed in seeds)
        {
            evaluated.Add(EvaluateItem(seed, parsedRefDate, refDisplay));
        }

        var totalCount = evaluated.Count;
        var knownDateCount = evaluated.Count(item => !item.IsDateUnknown);
        var unknownCount = evaluated.Count(item => item.IsDateUnknown || item.IsAmountUnknown);
        var overdueCount = evaluated.Count(item => item.IsOverdue);

        var pagedItems = evaluated.Take(validated.Limit).ToArray();
        var hasMore = pagedItems.Length < totalCount;

        var isOverdueBoundary = string.Equals(validated.Scenario, "overdue_boundary", StringComparison.Ordinal);
        var isUnknownScenario = !isOverdueBoundary
            && (string.Equals(validated.Scenario, "missing_only", StringComparison.Ordinal)
                || string.Equals(validated.Scenario, "invalid_fallback", StringComparison.Ordinal)
                || knownDateCount == 0);

        var foundationStatus = isUnknownScenario ? "unavailable" : "stale";
        var dueStateKind = isOverdueBoundary
            ? "sample_overdue_boundary"
            : isUnknownScenario
                ? "unknown_due_dates"
                : "sample_scheduled";

        var statusLabel = isOverdueBoundary
            ? $"Sample preview ({totalCount} boundary {(totalCount == 1 ? "entry" : "entries")} · {overdueCount} past-due sample)"
            : $"Sample preview ({totalCount} synthetic {(totalCount == 1 ? "entry" : "entries")})";

        var stateBadge = isOverdueBoundary
            ? OverdueBoundaryStateBadge
            : isUnknownScenario
                ? UnknownScenarioStateBadge
                : SampleScheduledStateBadge;

        var stateExplanation = isOverdueBoundary
            ? OverdueBoundaryExplanation
            : isUnknownScenario
                ? UnknownScenarioExplanation
                : SampleScheduledExplanation;

        var accessibleStateCopy = isOverdueBoundary
            ? OverdueBoundaryAccessibleCopy
            : isUnknownScenario
                ? UnknownScenarioAccessibleCopy
                : SampleScheduledAccessibleCopy;

        return PreviewValidationResult<PreviewUpcomingDueResult>.Success(
            new PreviewUpcomingDueResult(
                IsPreviewMode: true,
                Scenario: validated.Scenario,
                DueStateKind: dueStateKind,
                FoundationStatus: foundationStatus,
                StatusLabel: statusLabel,
                StateBadge: stateBadge,
                StateExplanation: stateExplanation,
                AccessibleStateCopy: accessibleStateCopy,
                ReferenceDate: validated.ReferenceDate,
                ReferenceDateDisplay: refDisplay,
                Items: Array.AsReadOnly(pagedItems),
                TotalCount: totalCount,
                HasMore: hasMore,
                KnownDateCount: knownDateCount,
                UnknownCount: unknownCount,
                OverdueCount: overdueCount,
                IsSynthetic: true,
                IsReadOnlyPreview: true,
                ActionsUnavailableNotice: ActionsUnavailableNoticeText));
    }

    private static NormalizedUpcomingDueSeed BuildNormalizedSeed(SyntheticPreviewUpcomingDueSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var idResult = PreviewQueryValidation.ValidateIdentifier(seed.Id, nameof(seed.Id));
        if (!idResult.IsValid)
        {
            throw new ArgumentException(idResult.Error!.Message, nameof(seed));
        }

        var currencyResult = PreviewQueryValidation.ValidateCurrency(seed.Currency, nameof(seed.Currency));
        if (!currencyResult.IsValid)
        {
            throw new ArgumentException(currencyResult.Error!.Message, nameof(seed));
        }

        var baseLabel = SanitizeNeutralText(seed.Label, "Unnamed fixture", nameof(seed.Label));
        var label = baseLabel.StartsWith("Sample · ", StringComparison.Ordinal)
            ? baseLabel
            : $"Sample · {baseLabel}";
        var category = SanitizeNeutralText(seed.Category, "Preview fixture", nameof(seed.Category));

        var normalizedDueDate = PreviewQueryValidation.NormalizeCalendarDateOrNull(seed.DueDate);
        var parsedDueDate = PreviewQueryValidation.TryParseSafeCalendarDate(normalizedDueDate);
        var dueDateDisplay = parsedDueDate is null ? UnknownValueText : FormatCalendarDate(parsedDueDate.Value);

        var normalizedAmount = PreviewQueryValidation.NormalizeOptionalPaiseOrNull(seed.AmountPaise?.Trim());
        var amountDisplay = FormatInrPaise(normalizedAmount);

        return new NormalizedUpcomingDueSeed(
            Id: idResult.Value!,
            Label: label,
            Category: category,
            Currency: currencyResult.Value!,
            DueDate: parsedDueDate,
            DueDateString: normalizedDueDate,
            DueDateDisplay: dueDateDisplay,
            AmountPaise: normalizedAmount,
            AmountDisplay: amountDisplay);
    }

    private static PreviewUpcomingDueItem EvaluateItem(
        NormalizedUpcomingDueSeed seed,
        DateOnly referenceDate,
        string referenceDateDisplay)
    {
        var isDateUnknown = seed.DueDate is null;
        var isAmountUnknown = seed.AmountPaise is null;

        if (isDateUnknown)
        {
            return new PreviewUpcomingDueItem(
                Id: seed.Id,
                Label: seed.Label,
                Category: seed.Category,
                Currency: seed.Currency,
                DueDate: null,
                DueDateDisplay: UnknownValueText,
                IsDateUnknown: true,
                TemporalStatus: "unknown",
                IsOverdue: false,
                DaysPastReference: null,
                PastDueContextLabel: "Due date is Not available · Unknown date cannot produce an overdue claim",
                DueStatusLabel: UnknownItemStatusBadge,
                AccessibleSummary: $"{seed.Label}. Due date status: Unknown (Not available; missing or unverified date). Not overdue (unknown date cannot produce an overdue claim). Due amount: {seed.AmountDisplay}. Pay and schedule actions unavailable.",
                AmountPaise: seed.AmountPaise,
                AmountDisplay: seed.AmountDisplay,
                IsAmountUnknown: isAmountUnknown,
                IsSynthetic: true,
                ReadOnlyNotice: ItemReadOnlyNotice);
        }

        var diffDays = referenceDate.DayNumber - seed.DueDate!.Value.DayNumber;

        string temporalStatus;
        bool isOverdue;
        string pastDueContextLabel;
        string dueStatusLabel;
        string accessibleSummary;

        if (diffDays > 0)
        {
            var dayUnit = diffDays == 1 ? "day" : "days";
            temporalStatus = "past_due";
            isOverdue = true;
            pastDueContextLabel = $"{diffDays} {dayUnit} past sample reference ({referenceDateDisplay}) · Informational sample only";
            dueStatusLabel = OverdueItemStatusBadge;
            accessibleSummary = $"{seed.Label}. Due date: {seed.DueDateDisplay} (Sample past-due fixture, {diffDays} {dayUnit} past sample reference {referenceDateDisplay}). Due amount: {seed.AmountDisplay}. Neutral informational preview only; pay and schedule actions unavailable.";
        }
        else if (diffDays == 0)
        {
            temporalStatus = "due_on_reference_date";
            isOverdue = false;
            pastDueContextLabel = $"Matches sample reference ({referenceDateDisplay}) · Not overdue";
            dueStatusLabel = DueOnReferenceItemStatusBadge;
            accessibleSummary = $"{seed.Label}. Due date: {seed.DueDateDisplay} (Sample fixture matching sample reference {referenceDateDisplay}, not overdue). Due amount: {seed.AmountDisplay}. Pay and schedule actions unavailable.";
        }
        else
        {
            var futureDays = Math.Abs(diffDays);
            var dayUnit = futureDays == 1 ? "day" : "days";
            temporalStatus = "upcoming";
            isOverdue = false;
            pastDueContextLabel = $"{futureDays} {dayUnit} after sample reference ({referenceDateDisplay}) · Not overdue";
            dueStatusLabel = SampleItemStatusBadge;
            accessibleSummary = $"{seed.Label}. Due date: {seed.DueDateDisplay} (Sample fixture). Due amount: {seed.AmountDisplay}. Pay and schedule actions unavailable.";
        }

        return new PreviewUpcomingDueItem(
            Id: seed.Id,
            Label: seed.Label,
            Category: seed.Category,
            Currency: seed.Currency,
            DueDate: seed.DueDateString,
            DueDateDisplay: seed.DueDateDisplay,
            IsDateUnknown: false,
            TemporalStatus: temporalStatus,
            IsOverdue: isOverdue,
            DaysPastReference: diffDays,
            PastDueContextLabel: pastDueContextLabel,
            DueStatusLabel: dueStatusLabel,
            AccessibleSummary: accessibleSummary,
            AmountPaise: seed.AmountPaise,
            AmountDisplay: seed.AmountDisplay,
            IsAmountUnknown: isAmountUnknown,
            IsSynthetic: true,
            ReadOnlyNotice: ItemReadOnlyNotice);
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

    private static string FormatCalendarDate(DateOnly date) =>
        string.Create(CultureInfo.InvariantCulture, $"{date.Day:00} {MonthNames[date.Month - 1]} {date.Year:0000}");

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
