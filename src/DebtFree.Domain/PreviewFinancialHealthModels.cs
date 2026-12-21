namespace DebtFree.Domain;

/// <summary>
/// Immutable constants for the synthetic local preview DTI readiness and emergency safety buffer contracts.
/// </summary>
public static class PreviewFinancialHealthConstants
{
    public const string DefaultCurrency = PreviewContractConstants.DefaultCurrency;
    public const string VerificationStatus = PreviewContractConstants.VerificationStatusNotBankVerified;
    public const string ProvenanceStatusSyntheticPreview = PreviewContractConstants.ProvenanceStatusSyntheticPreview;
    public const string ProvenanceStatusUnavailable = PreviewContractConstants.ProvenanceStatusUnavailable;

    public const string BoundaryNotice =
        "Synthetic financial health preview · Strictly illustrative local calculation · Not bank-verified and no financial advice or creditworthiness judgment is implied";

    public const string DtiRecommendationNotice =
        "Illustrative synthetic ratio only. No lending decision, debt elimination promise, or personalized financial advice is implied.";

    public const string BufferRecommendationNotice =
        "Illustrative synthetic buffer calculation only. No savings guarantee, lending recommendation, or personalized financial advice is implied.";

    public const string DtiScenarioSampleHealthy = "sample_healthy";
    public const string DtiScenarioSampleModerate = "sample_moderate";
    public const string DtiScenarioSampleStrained = "sample_strained";
    public const string DtiScenarioZeroObligations = "zero_obligations";
    public const string DtiScenarioZeroIncome = "zero_income";
    public const string DtiScenarioMissingInputs = "missing_inputs";
    public const string DefaultDtiScenario = DtiScenarioSampleModerate;

    public const int HealthyMaxExclusiveBps = 3600;
    public const int ModerateMinInclusiveBps = 3600;
    public const int ModerateMaxInclusiveBps = 4300;
    public const int StrainedMinExclusiveBps = 4300;
    public const int MaxBasisPoints = 1_000_000;

    public const string BandUnavailable = "unavailable";
    public const string BandHealthy = "healthy";
    public const string BandModerate = "moderate";
    public const string BandStrained = "strained";

    public const string BandLabelUnavailable = "Unavailable";
    public const string BandLabelHealthy = "Healthy (< 36.00%)";
    public const string BandLabelModerate = "Moderate (36.00% - 43.00%)";
    public const string BandLabelStrained = "Strained (> 43.00%)";

    public const string BufferScenarioSampleShortfall = "sample_shortfall";
    public const string BufferScenarioSampleOnTarget = "sample_on_target";
    public const string BufferScenarioSampleSurplus = "sample_surplus";
    public const string BufferScenarioZeroReserve = "zero_reserve";
    public const string BufferScenarioZeroEssentials = "zero_essentials";
    public const string BufferScenarioMissingInputs = "missing_inputs";
    public const string DefaultBufferScenario = BufferScenarioSampleShortfall;

    public const int MinTargetMonths = 1;
    public const int MaxTargetMonths = 12;
    public const int DefaultTargetMonths = 3;
    public const int MaxCoverageMonthsTenths = 12_000;

    public const string BufferStatusUnavailable = "unavailable";
    public const string BufferStatusShortfall = "shortfall";
    public const string BufferStatusOnTarget = "on_target";
    public const string BufferStatusSurplus = "surplus";

    public const string StatusLabelUnavailable = "Unavailable";
    public const string StatusLabelShortfall = "Shortfall below target";
    public const string StatusLabelOnTarget = "On target";
    public const string StatusLabelSurplus = "Surplus above target";

    public const string UnavailableReasonMissingInputs = "missing_inputs";
    public const string UnavailableReasonZeroIncome = "zero_income";
    public const string UnavailableReasonZeroEssentialExpenses = "zero_essential_expenses";

    public static readonly IReadOnlyList<string> AllowedDtiScenarios = Array.AsReadOnly(
    [
        DtiScenarioSampleHealthy,
        DtiScenarioSampleModerate,
        DtiScenarioSampleStrained,
        DtiScenarioZeroObligations,
        DtiScenarioZeroIncome,
        DtiScenarioMissingInputs
    ]);

    public static readonly IReadOnlyList<string> AllowedDtiBands = Array.AsReadOnly(
    [
        BandUnavailable,
        BandHealthy,
        BandModerate,
        BandStrained
    ]);

    public static readonly IReadOnlyList<string> AllowedBufferScenarios = Array.AsReadOnly(
    [
        BufferScenarioSampleShortfall,
        BufferScenarioSampleOnTarget,
        BufferScenarioSampleSurplus,
        BufferScenarioZeroReserve,
        BufferScenarioZeroEssentials,
        BufferScenarioMissingInputs
    ]);

    public static readonly IReadOnlyList<string> AllowedBufferStatuses = Array.AsReadOnly(
    [
        BufferStatusUnavailable,
        BufferStatusShortfall,
        BufferStatusOnTarget,
        BufferStatusSurplus
    ]);

    public static readonly IReadOnlyList<string> PreservedDeliveryGates =
        PreviewAccountConsentConstants.PreservedDeliveryGates;
}

/// <summary>
/// Immutable synthetic scenario seed for deterministic DTI readiness calculation.
/// </summary>
public sealed record SyntheticDtiScenarioSeed(
    string Scenario,
    string? MonthlyIncomePaise,
    string? MonthlyObligationsPaise,
    bool IsSynthetic,
    bool IsVerifiedSource);

/// <summary>
/// Immutable synthetic scenario seed for deterministic emergency safety buffer calculation.
/// </summary>
public sealed record SyntheticEmergencyBufferScenarioSeed(
    string Scenario,
    string? LiquidReservePaise,
    string? MonthlyEssentialPaise,
    bool IsSynthetic,
    bool IsVerifiedSource);

/// <summary>
/// Read-only synthetic DTI readiness projection using exact integer basis points.
/// </summary>
public sealed record PreviewDtiReadinessResult(
    string Currency,
    string Scenario,
    string? MonthlyIncomePaise,
    string? MonthlyObligationsPaise,
    int? DtiBasisPoints,
    string Band,
    string BandLabel,
    bool IsAvailable,
    string? UnavailableReason,
    int HealthyThresholdBps,
    int ModerateUpperThresholdBps,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice);

/// <summary>
/// Read-only synthetic emergency safety buffer projection using exact BigInteger integer-paise arithmetic.
/// </summary>
public sealed record PreviewEmergencyBufferResult(
    string Currency,
    string Scenario,
    int TargetMonths,
    string? LiquidReservePaise,
    string? MonthlyEssentialPaise,
    string? TargetBufferPaise,
    string? ShortfallOrSurplusPaise,
    string? ShortfallPaise,
    string? SurplusPaise,
    int? CoverageMonthsTenths,
    string BufferStatus,
    string StatusLabel,
    bool IsAvailable,
    string? UnavailableReason,
    bool IsSynthetic,
    bool IsVerifiedSource,
    bool IsReadOnlyPreview,
    string ProvenanceStatus,
    string BoundaryNotice,
    string RecommendationNotice);
