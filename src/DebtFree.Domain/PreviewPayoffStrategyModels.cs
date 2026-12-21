namespace DebtFree.Domain;

/// <summary>
/// Immutable constants for the synthetic local preview payment schedule and payoff strategy contracts.
/// </summary>
public static class PreviewPayoffStrategyConstants
{
    public const string DefaultCurrency = PreviewContractConstants.DefaultCurrency;
    public const string DefaultReferenceDate = PreviewContractConstants.DefaultReferenceDate;
    public const string DefaultExtraMonthlyPaymentPaise = "0";

    public const string StrategySnowball = "snowball";
    public const string StrategyAvalanche = "avalanche";
    public const string DefaultScheduleStrategy = StrategySnowball;
    public const string DefaultSavingsStrategy = StrategyAvalanche;

    public const string OrderingRuleSnowball = "lowest_balance_first";
    public const string OrderingRuleAvalanche = "highest_apr_first";

    public const int InstallmentDueDayOfMonth = 5;

    public const int MinLimit = 1;
    public const int MaxLimit = 120;
    public const int DefaultLimit = 24;

    public const int MinOffset = 0;
    public const int MaxOffset = 1000;
    public const int DefaultOffset = 0;

    public const int MaxMonths = 600;

    public const string InitialTotalPrincipalPaise = "14000000";
    public const string BaseMonthlyBudgetPaise = "1000000";

    public const string ProvenanceStatus = PreviewContractConstants.ProvenanceStatusSyntheticPreview;

    public const string BoundaryNotice =
        "Synthetic payoff preview · Strictly illustrative local simulation · Not bank-verified and no financial recommendation or debt elimination promise is implied";

    public const string RecommendationNotice =
        "Illustrative synthetic comparison only. No debt elimination promise, repayment advice, or financial recommendation is implied.";

    public static readonly IReadOnlyList<string> AllowedStrategies = Array.AsReadOnly(
    [
        StrategySnowball,
        StrategyAvalanche
    ]);

    public static readonly IReadOnlyList<string> PreservedDeliveryGates =
        PreviewAccountConsentConstants.PreservedDeliveryGates;
}

/// <summary>
/// Immutable synthetic debt fixture seed used for deterministic integer-paise payoff simulation.
/// </summary>
public sealed record SyntheticPayoffDebtSeed(
    string Id,
    string Label,
    string Category,
    string Currency,
    string BalancePaise,
    string MinimumDuePaise,
    int AnnualRateBasisPoints,
    string AnnualRateLabel,
    bool IsSynthetic,
    bool IsVerifiedSource);

/// <summary>
/// Single monthly synthetic payment schedule installment in exact non-negative integer paise.
/// </summary>
public sealed record PaymentScheduleInstallment(
    int InstallmentNumber,
    string DueDate,
    string PrincipalPaise,
    string InterestPaise,
    string TotalPaise,
    string RemainingBalancePaise);

/// <summary>
/// Read-only paginated synthetic payment schedule projection.
/// </summary>
public sealed record PreviewPaymentScheduleResult(
    string Currency,
    string Strategy,
    string ExtraMonthlyPaymentPaise,
    string ReferenceDate,
    IReadOnlyList<PaymentScheduleInstallment> Installments,
    int InstallmentCount,
    int TotalCount,
    int Limit,
    int Offset,
    bool HasMore,
    string TotalPrincipalPaise,
    string TotalInterestPaise,
    string TotalPaidPaise,
    string DebtFreeDate,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice);

/// <summary>
/// Summary payoff outcome for a single synthetic ordering strategy.
/// </summary>
public sealed record PayoffStrategyOutcome(
    string Strategy,
    string OrderingRule,
    int PayoffMonths,
    string TotalInterestPaise,
    string TotalPrincipalPaise,
    string TotalPaidPaise,
    string DebtFreeDate);

/// <summary>
/// Read-only side-by-side synthetic comparison of snowball and avalanche payoff strategies.
/// </summary>
public sealed record PreviewPayoffStrategiesResult(
    string Currency,
    string ReferenceDate,
    string ExtraMonthlyPaymentPaise,
    PayoffStrategyOutcome Snowball,
    PayoffStrategyOutcome Avalanche,
    string InterestDifferencePaise,
    int MonthsDifference,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice);

/// <summary>
/// Read-only simulation comparing baseline vs accelerated payoff for a synthetic strategy.
/// </summary>
public sealed record PreviewInterestSavingsResult(
    string Currency,
    string Strategy,
    string ReferenceDate,
    string ExtraMonthlyPaymentPaise,
    int BaselinePayoffMonths,
    string BaselineTotalInterestPaise,
    string BaselineDebtFreeDate,
    int AcceleratedPayoffMonths,
    string AcceleratedTotalInterestPaise,
    string AcceleratedDebtFreeDate,
    string TotalInterestSavedPaise,
    int MonthsSaved,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice);
