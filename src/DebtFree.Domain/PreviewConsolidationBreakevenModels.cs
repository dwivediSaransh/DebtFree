namespace DebtFree.Domain;

/// <summary>
/// Immutable constants for the synthetic local preview lump-sum impact and consolidation breakeven contracts.
/// </summary>
public static class PreviewConsolidationBreakevenConstants
{
    public const string DefaultCurrency = PreviewContractConstants.DefaultCurrency;
    public const string DefaultReferenceDate = PreviewContractConstants.DefaultReferenceDate;
    public const string VerificationStatus = PreviewContractConstants.VerificationStatusNotBankVerified;
    public const string ProvenanceStatusSyntheticPreview = PreviewContractConstants.ProvenanceStatusSyntheticPreview;
    public const string ProvenanceStatusUnavailable = PreviewContractConstants.ProvenanceStatusUnavailable;

    public const string BoundaryNotice =
        "Synthetic consolidation preview · Strictly illustrative local calculation · Not bank-verified and no financial advice or creditworthiness judgment is implied";

    public const string LumpSumRecommendationNotice =
        "Illustrative synthetic impact calculation only. No debt elimination promise, repayment advice, or lender endorsement is implied.";

    public const string ConsolidationRecommendationNotice =
        "Illustrative synthetic breakeven comparison only. No debt elimination promise, loan offer, or personalized financial advice is implied.";

    public const string NonAdviceNotice =
        "Informational calculation only. Zero lender endorsement, credit approval, or financial advice is provided.";

    public const string LumpSumScenarioSampleTargeted = "sample_targeted";
    public const string LumpSumScenarioSamplePortfolio = "sample_portfolio";
    public const string LumpSumScenarioZeroLumpSum = "zero_lump_sum";
    public const string LumpSumScenarioMissingInputs = "missing_inputs";
    public const string DefaultLumpSumScenario = LumpSumScenarioSampleTargeted;
    public const string DefaultLumpSumStrategy = PreviewPayoffStrategyConstants.StrategyAvalanche;

    public const string TargetBucketPersonalMicro = "fixture-personal-micro";
    public const string TargetBucketCreditCard = "fixture-credit-card";
    public const string TargetBucketConsumerLine = "fixture-consumer-line";

    public const string ConsolidationScenarioSampleFavorable = "sample_favorable";
    public const string ConsolidationScenarioSampleUnfavorableApr = "sample_unfavorable_apr";
    public const string ConsolidationScenarioSampleFeeHeavy = "sample_fee_heavy";
    public const string ConsolidationScenarioZeroFee = "zero_fee";
    public const string ConsolidationScenarioMissingInputs = "missing_inputs";
    public const string DefaultConsolidationScenario = ConsolidationScenarioSampleFavorable;

    public const int MinAprBps = 0;
    public const int MaxAprBps = 10_000;
    public const int MinTermMonths = 1;
    public const int MaxTermMonths = 360;
    public const int MaxSimulationMonths = PreviewPayoffStrategyConstants.MaxMonths;

    public const string NetOutcomeUnavailable = "unavailable";
    public const string NetOutcomeNetSavings = "net_savings";
    public const string NetOutcomeNetCost = "net_cost";
    public const string NetOutcomeBreakEven = "break_even";

    public const string UnavailableReasonMissingInputs = "missing_inputs";

    public static readonly IReadOnlyList<string> AllowedLumpSumScenarios = Array.AsReadOnly(
    [
        LumpSumScenarioSampleTargeted,
        LumpSumScenarioSamplePortfolio,
        LumpSumScenarioZeroLumpSum,
        LumpSumScenarioMissingInputs
    ]);

    public static readonly IReadOnlyList<string> AllowedTargetBuckets = Array.AsReadOnly(
    [
        TargetBucketPersonalMicro,
        TargetBucketCreditCard,
        TargetBucketConsumerLine
    ]);

    public static readonly IReadOnlyList<string> AllowedConsolidationScenarios = Array.AsReadOnly(
    [
        ConsolidationScenarioSampleFavorable,
        ConsolidationScenarioSampleUnfavorableApr,
        ConsolidationScenarioSampleFeeHeavy,
        ConsolidationScenarioZeroFee,
        ConsolidationScenarioMissingInputs
    ]);

    public static readonly IReadOnlyList<string> AllowedNetOutcomes = Array.AsReadOnly(
    [
        NetOutcomeUnavailable,
        NetOutcomeNetSavings,
        NetOutcomeNetCost,
        NetOutcomeBreakEven
    ]);

    public static readonly IReadOnlyList<string> PreservedDeliveryGates =
        PreviewAccountConsentConstants.PreservedDeliveryGates;
}

/// <summary>
/// Immutable synthetic scenario seed for deterministic lump-sum principal impact calculation.
/// </summary>
public sealed record SyntheticLumpSumScenarioSeed(
    string Scenario,
    string? LumpSumPaise,
    string? TargetBucketId,
    bool IsSynthetic,
    bool IsVerifiedSource);

/// <summary>
/// Immutable synthetic scenario seed for deterministic consolidation breakeven calculation.
/// </summary>
public sealed record SyntheticConsolidationScenarioSeed(
    string Scenario,
    int? ProposedAprBps,
    int? ProposedTermMonths,
    string? ProcessingFeePaise,
    bool IsSynthetic,
    bool IsVerifiedSource);

/// <summary>
/// Read-only synthetic lump-sum principal impact projection using exact BigInteger integer-paise arithmetic.
/// </summary>
public sealed record PreviewLumpSumImpactResult(
    string Currency,
    string Scenario,
    string Strategy,
    string? TargetBucketId,
    string? LumpSumPaise,
    string? AppliedLumpSumPaise,
    string? ExcessUnappliedPaise,
    string ReferenceDate,
    int? BaselineMonthsRemaining,
    string? BaselineTotalInterestPaise,
    int? RevisedMonthsRemaining,
    string? RevisedTotalInterestPaise,
    int? MonthsSaved,
    string? InterestSavedPaise,
    bool IsAvailable,
    string? UnavailableReason,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice);

/// <summary>
/// Read-only synthetic consolidation breakeven projection using exact BigInteger basis-point and integer-paise arithmetic.
/// </summary>
public sealed record PreviewConsolidationBreakevenResult(
    string Currency,
    string Scenario,
    string? TotalPrincipalPaise,
    int? CurrentWeightedAprBps,
    int? CurrentBaselineMonths,
    string? CurrentTotalInterestPaise,
    int? ProposedAprBps,
    int? ProposedTermMonths,
    string? ProcessingFeePaise,
    string? ProposedMonthlyInstallmentPaise,
    string? ProposedTotalInterestPaise,
    string? ProposedTotalCostPaise,
    string? NetSavingsOrCostPaise,
    string? NetSavingsPaise,
    string? NetCostPaise,
    string NetOutcome,
    int? BreakevenMonths,
    bool IsFavorable,
    bool IsHigherAprWarning,
    bool IsAvailable,
    string? UnavailableReason,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice,
    string NonAdviceNotice);
