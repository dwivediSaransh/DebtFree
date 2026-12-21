namespace DebtFree.Domain;

public static class PreviewDraftConstants
{
    public const string SampleDraftNotice =
        "Local sample draft · In-memory preview only · No server sync or durable write";

    public const string SampleDraftBoundaryExplanation =
        "Draft calculations and sample summaries are strictly illustrative and kept in local memory. No financial account or identity data is collected or transmitted, and no promises of debt elimination or legal relief are made.";

    public const string SummaryBoundaryNotice =
        "Synthetic payoff summary · Strictly illustrative and non-transactional · Projections and credit scores unavailable";

    public const int MaxLabelLength = 100;
    public const string MaxRupeesDisplay = "9,999,999,999,999,999.99";

    public const string ProjectionStatusUnavailable = "UNAVAILABLE";
    public const string ProjectedDebtFreeDateDisplayUnavailable = "Unavailable in local preview";
    public const string EstimatedInterestDisplayUnavailable = "Unavailable in local preview";
    public const string AprStatusUnavailable = "UNAVAILABLE";
    public const string CreditScoreStatusUnavailable = "UNAVAILABLE";
    public const string BureauScoreStatusUnavailable = "UNAVAILABLE";
    public const string StrategyRecommendationUnavailable = "UNAVAILABLE";

    public const string RecommendationNotice =
        "No repayment recommendations, prioritization advice (snowball/avalanche), or payoff projections are provided. Preview is strictly descriptive and synthetic.";

    public const string SyntheticDraftIdPrefix = "sample-draft:";
    public const string SyntheticSummaryIdPrefix = "sample-summary:";
}

public sealed record DraftFieldError(
    string Field,
    string Code,
    string Message,
    string AccessibilityMessage);

public sealed record PreviewDraftValidationResult(
    bool IsValid,
    string? Label,
    string Currency,
    string? AmountPaise,
    string FormattedAmount,
    string? DueDate,
    string DueDateDisplay,
    bool IsDateUnknown,
    bool IsOverdue,
    IReadOnlyList<DraftFieldError> Errors,
    bool IsSynthetic,
    bool IsReadOnlyPreview,
    bool IsNonTransactional,
    string BoundaryNotice);

public sealed record PreviewPayoffSummaryResult(
    string Currency,
    string? TotalOutstandingPaise,
    string FormattedTotalOutstanding,
    int TotalDraftCount,
    int TotalSourceCount,
    int TotalCombinedCount,
    string? EarliestDueDate,
    string EarliestDueDateDisplay,
    bool IsEarliestDateUnknown,
    int OverdueCount,
    string ProjectionStatus,
    string? ProjectedDebtFreeDate,
    string ProjectedDebtFreeDateDisplay,
    string? EstimatedInterestPaise,
    string EstimatedInterestDisplay,
    string AprStatus,
    string CreditScoreStatus,
    string BureauScoreStatus,
    string StrategyRecommendation,
    string RecommendationNotice,
    bool IsSynthetic,
    bool IsReadOnlyPreview,
    string BoundaryNotice,
    string ProvenanceStatus);

public sealed record DraftDebtInput(
    string? Label,
    string? Amount,
    string? DueDate = null,
    string? Currency = "INR");

public sealed record AmountValidationResult(
    bool IsValid,
    string? ParsedPaise,
    DraftFieldError? Error);

public sealed record DueDateValidationResult(
    bool IsValid,
    string? SanitizedDueDate,
    string DueDateDisplay,
    bool IsDateUnknown,
    bool IsOverdue,
    DraftFieldError? Error);
