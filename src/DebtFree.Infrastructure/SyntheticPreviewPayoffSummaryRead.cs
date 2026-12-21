namespace DebtFree.Infrastructure;

using System.Globalization;
using System.Numerics;
using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable item seed used to populate synthetic payoff summary scenarios.
/// </summary>
public sealed record SyntheticSummaryItemSeed(
    string Id,
    string Label,
    bool IsDraft,
    string? AmountPaise,
    string? DueDate);

/// <summary>
/// Immutable in-memory repository serving bounded synthetic payoff-summary previews.
/// Aggregates synthetic active debt fixtures and local in-memory draft snapshots,
/// sums exact integer-paise amounts without floating-point error, computes counts,
/// identifies earliest due dates, and explicitly discloses UNAVAILABLE projection, APR,
/// and credit/bureau score states.
/// </summary>
public sealed class SyntheticPreviewPayoffSummaryRead : IPreviewPayoffSummaryRead
{
    public const string DefaultScenario = "sample_aggregate";

    public static readonly IReadOnlyList<string> AllowedScenarios =
    [
        "sample_aggregate",
        "zero_drafts",
        "missing_amounts",
        "high_balance",
        "sample_empty"
    ];

    private static readonly HashSet<string> AllowedScenarioSet = new(AllowedScenarios, StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<SyntheticSummaryItemSeed>> Scenarios =
        new Dictionary<string, IReadOnlyList<SyntheticSummaryItemSeed>>(StringComparer.Ordinal)
        {
            ["sample_aggregate"] =
            [
                new("source-housing", "Housing Loan", IsDraft: false, AmountPaise: "25000000", DueDate: "2026-12-05"),
                new("source-credit-card", "Credit Card", IsDraft: false, AmountPaise: "4500000", DueDate: "2026-12-15"),
                new("source-personal", "Personal Loan", IsDraft: false, AmountPaise: "12500000", DueDate: "2026-12-20"),
                new("sample-draft-1", "Sample Draft - Emergency Loan", IsDraft: true, AmountPaise: "1500000", DueDate: "2026-11-25"),
                new("sample-draft-2", "Sample Draft - Equipment Finance", IsDraft: true, AmountPaise: "3500000", DueDate: "2026-12-10")
            ],
            ["zero_drafts"] =
            [
                new("source-housing", "Housing Loan", IsDraft: false, AmountPaise: "25000000", DueDate: "2026-12-05"),
                new("source-credit-card", "Credit Card", IsDraft: false, AmountPaise: "4500000", DueDate: "2026-12-15"),
                new("source-personal", "Personal Loan", IsDraft: false, AmountPaise: "12500000", DueDate: "2026-12-20")
            ],
            ["missing_amounts"] =
            [
                new("source-unscheduled", "Unscheduled Facility", IsDraft: false, AmountPaise: null, DueDate: null),
                new("source-missing-bal", "Disputed Facility", IsDraft: false, AmountPaise: null, DueDate: "2026-12-25"),
                new("draft-unspecified", "Unspecified Draft", IsDraft: true, AmountPaise: null, DueDate: null)
            ],
            ["high_balance"] =
            [
                new("source-large", "Large Commercial Facility", IsDraft: false, AmountPaise: "450000000000000000", DueDate: "2026-12-01"),
                new("draft-large", "Large Structured Obligation", IsDraft: true, AmountPaise: "500000000000000000", DueDate: "2026-12-05")
            ],
            ["sample_empty"] = Array.Empty<SyntheticSummaryItemSeed>()
        };

    public PreviewValidationResult<PreviewPayoffSummaryResult> GetPreviewPayoffSummary(
        string? scenario = null,
        bool? includeDrafts = null,
        string? referenceDate = null)
    {
        var resolvedScenario = string.IsNullOrWhiteSpace(scenario) ? DefaultScenario : scenario.Trim();
        if (!AllowedScenarioSet.Contains(resolvedScenario))
        {
            return PreviewValidationResult<PreviewPayoffSummaryResult>.Failure(
                "INVALID_SCENARIO",
                $"Scenario must be one of: {string.Join(", ", AllowedScenarios)}.",
                "scenario");
        }

        var resolvedRefDate = string.IsNullOrWhiteSpace(referenceDate)
            ? PreviewContractConstants.DefaultReferenceDate
            : referenceDate.Trim();

        var dateValidation = PreviewDraftValidation.ValidateDueDate(resolvedRefDate);
        if (!dateValidation.IsValid || dateValidation.IsDateUnknown || dateValidation.SanitizedDueDate is null)
        {
            return PreviewValidationResult<PreviewPayoffSummaryResult>.Failure(
                "INVALID_CALENDAR_DATE",
                "Reference date must be a valid calendar date in YYYY-MM-DD format (year 1900..2100).",
                "referenceDate");
        }

        var shouldIncludeDrafts = includeDrafts ?? true;
        var allSeeds = Scenarios[resolvedScenario];
        var relevantItems = shouldIncludeDrafts
            ? allSeeds
            : allSeeds.Where(s => !s.IsDraft).ToArray();

        var totalDraftCount = shouldIncludeDrafts ? allSeeds.Count(s => s.IsDraft) : 0;
        var totalSourceCount = allSeeds.Count(s => !s.IsDraft);
        var totalCombinedCount = totalDraftCount + totalSourceCount;

        BigInteger totalPaise = BigInteger.Zero;
        var hasAnyAmount = false;
        string? earliestDueDate = null;
        var overdueCount = 0;

        foreach (var item in relevantItems)
        {
            if (item.AmountPaise is not null)
            {
                var amountVal = PreviewDraftValidation.ValidatePaiseAmount(item.AmountPaise);
                if (amountVal.IsValid && amountVal.ParsedPaise is not null)
                {
                    totalPaise += BigInteger.Parse(amountVal.ParsedPaise, CultureInfo.InvariantCulture);
                    hasAnyAmount = true;
                }
            }

            if (!string.IsNullOrWhiteSpace(item.DueDate))
            {
                var itemDueVal = PreviewDraftValidation.ValidateDueDate(item.DueDate, resolvedRefDate);
                if (itemDueVal.IsValid && !itemDueVal.IsDateUnknown && itemDueVal.SanitizedDueDate is not null)
                {
                    if (earliestDueDate is null || string.CompareOrdinal(itemDueVal.SanitizedDueDate, earliestDueDate) < 0)
                    {
                        earliestDueDate = itemDueVal.SanitizedDueDate;
                    }

                    if (itemDueVal.IsOverdue)
                    {
                        overdueCount++;
                    }
                }
            }
        }

        string? totalOutstandingPaise = null;
        string formattedTotalOutstanding;

        if (hasAnyAmount)
        {
            totalOutstandingPaise = totalPaise.ToString(CultureInfo.InvariantCulture);
            formattedTotalOutstanding = PreviewDraftValidation.FormatPaise(totalOutstandingPaise);
        }
        else
        {
            totalOutstandingPaise = null;
            formattedTotalOutstanding = "Not available";
        }

        string earliestDueDateDisplay;
        bool isEarliestDateUnknown;

        if (earliestDueDate is not null && DateTime.TryParseExact(earliestDueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEarliest))
        {
            earliestDueDateDisplay = parsedEarliest.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
            isEarliestDateUnknown = false;
        }
        else
        {
            earliestDueDateDisplay = "Not specified";
            isEarliestDateUnknown = true;
            earliestDueDate = null;
        }

        var result = new PreviewPayoffSummaryResult(
            Currency: PreviewContractConstants.DefaultCurrency,
            TotalOutstandingPaise: totalOutstandingPaise,
            FormattedTotalOutstanding: formattedTotalOutstanding,
            TotalDraftCount: totalDraftCount,
            TotalSourceCount: totalSourceCount,
            TotalCombinedCount: totalCombinedCount,
            EarliestDueDate: earliestDueDate,
            EarliestDueDateDisplay: earliestDueDateDisplay,
            IsEarliestDateUnknown: isEarliestDateUnknown,
            OverdueCount: overdueCount,
            ProjectionStatus: PreviewDraftConstants.ProjectionStatusUnavailable,
            ProjectedDebtFreeDate: null,
            ProjectedDebtFreeDateDisplay: PreviewDraftConstants.ProjectedDebtFreeDateDisplayUnavailable,
            EstimatedInterestPaise: null,
            EstimatedInterestDisplay: PreviewDraftConstants.EstimatedInterestDisplayUnavailable,
            AprStatus: PreviewDraftConstants.AprStatusUnavailable,
            CreditScoreStatus: PreviewDraftConstants.CreditScoreStatusUnavailable,
            BureauScoreStatus: PreviewDraftConstants.BureauScoreStatusUnavailable,
            StrategyRecommendation: PreviewDraftConstants.StrategyRecommendationUnavailable,
            RecommendationNotice: PreviewDraftConstants.RecommendationNotice,
            IsSynthetic: true,
            IsReadOnlyPreview: true,
            BoundaryNotice: PreviewDraftConstants.SummaryBoundaryNotice,
            ProvenanceStatus: PreviewContractConstants.ProvenanceStatusSyntheticPreview);

        return PreviewValidationResult<PreviewPayoffSummaryResult>.Success(result);
    }
}
