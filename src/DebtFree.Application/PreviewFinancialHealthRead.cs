namespace DebtFree.Application;

using System.Globalization;
using System.Numerics;
using DebtFree.Domain;

/// <summary>
/// Pure application port for synthetic DTI readiness and emergency safety buffer calculations.
/// </summary>
public interface IPreviewFinancialHealthRead
{
    PreviewValidationResult<PreviewDtiReadinessResult> GetPreviewDtiReadiness(
        string? scenario = null,
        string? monthlyIncomePaise = null,
        string? monthlyObligationsPaise = null);

    PreviewValidationResult<PreviewEmergencyBufferResult> GetPreviewEmergencyBuffer(
        string? scenario = null,
        string? liquidReservePaise = null,
        string? monthlyEssentialPaise = null,
        int? targetMonths = null);

    PreviewValidationResult<string> ValidateDtiScenario(
        string? scenario,
        string fieldName = "scenario");

    PreviewValidationResult<string> ValidateBufferScenario(
        string? scenario,
        string fieldName = "scenario");

    PreviewValidationResult<string?> ValidateOptionalPaiseOverride(
        string? paise,
        string fieldName);

    PreviewValidationResult<int> ValidateTargetMonths(
        int? targetMonths,
        string fieldName = "targetMonths");
}

/// <summary>
/// Pure BigInteger basis-point and integer-paise calculation reader and validator for
/// synthetic DTI readiness and emergency safety buffer projections.
/// Zero floating-point money math, zero persistence, and zero token generation.
/// </summary>
public class PreviewFinancialHealthRead : IPreviewFinancialHealthRead
{
    public static readonly IReadOnlyDictionary<string, SyntheticDtiScenarioSeed> DefaultDtiSeeds =
        new Dictionary<string, SyntheticDtiScenarioSeed>(StringComparer.Ordinal)
        {
            [PreviewFinancialHealthConstants.DtiScenarioSampleHealthy] = new(
                Scenario: PreviewFinancialHealthConstants.DtiScenarioSampleHealthy,
                MonthlyIncomePaise: "10000000",
                MonthlyObligationsPaise: "2500000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.DtiScenarioSampleModerate] = new(
                Scenario: PreviewFinancialHealthConstants.DtiScenarioSampleModerate,
                MonthlyIncomePaise: "10000000",
                MonthlyObligationsPaise: "4000000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.DtiScenarioSampleStrained] = new(
                Scenario: PreviewFinancialHealthConstants.DtiScenarioSampleStrained,
                MonthlyIncomePaise: "10000000",
                MonthlyObligationsPaise: "5200000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.DtiScenarioZeroObligations] = new(
                Scenario: PreviewFinancialHealthConstants.DtiScenarioZeroObligations,
                MonthlyIncomePaise: "10000000",
                MonthlyObligationsPaise: "0",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.DtiScenarioZeroIncome] = new(
                Scenario: PreviewFinancialHealthConstants.DtiScenarioZeroIncome,
                MonthlyIncomePaise: "0",
                MonthlyObligationsPaise: "2500000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.DtiScenarioMissingInputs] = new(
                Scenario: PreviewFinancialHealthConstants.DtiScenarioMissingInputs,
                MonthlyIncomePaise: null,
                MonthlyObligationsPaise: null,
                IsSynthetic: true,
                IsVerifiedSource: false)
        }.AsReadOnly();

    public static readonly IReadOnlyDictionary<string, SyntheticEmergencyBufferScenarioSeed> DefaultEmergencyBufferSeeds =
        new Dictionary<string, SyntheticEmergencyBufferScenarioSeed>(StringComparer.Ordinal)
        {
            [PreviewFinancialHealthConstants.BufferScenarioSampleShortfall] = new(
                Scenario: PreviewFinancialHealthConstants.BufferScenarioSampleShortfall,
                LiquidReservePaise: "4500000",
                MonthlyEssentialPaise: "3000000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.BufferScenarioSampleOnTarget] = new(
                Scenario: PreviewFinancialHealthConstants.BufferScenarioSampleOnTarget,
                LiquidReservePaise: "9000000",
                MonthlyEssentialPaise: "3000000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.BufferScenarioSampleSurplus] = new(
                Scenario: PreviewFinancialHealthConstants.BufferScenarioSampleSurplus,
                LiquidReservePaise: "15000000",
                MonthlyEssentialPaise: "3000000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.BufferScenarioZeroReserve] = new(
                Scenario: PreviewFinancialHealthConstants.BufferScenarioZeroReserve,
                LiquidReservePaise: "0",
                MonthlyEssentialPaise: "3000000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.BufferScenarioZeroEssentials] = new(
                Scenario: PreviewFinancialHealthConstants.BufferScenarioZeroEssentials,
                LiquidReservePaise: "4500000",
                MonthlyEssentialPaise: "0",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewFinancialHealthConstants.BufferScenarioMissingInputs] = new(
                Scenario: PreviewFinancialHealthConstants.BufferScenarioMissingInputs,
                LiquidReservePaise: null,
                MonthlyEssentialPaise: null,
                IsSynthetic: true,
                IsVerifiedSource: false)
        }.AsReadOnly();

    public static readonly SyntheticProvenanceInfo DefaultProvenance = new(
        IsSynthetic: true,
        IsVerifiedSource: false,
        ProvenanceStatus: PreviewFinancialHealthConstants.ProvenanceStatusSyntheticPreview,
        IsReadOnlyPreview: true,
        Notes: "All DTI readiness and emergency safety buffer previews operate exclusively on immutable in-memory synthetic seeds or caller-supplied synthetic preview inputs. No real customer income, expenses, reserves, or bank accounts are modeled.");

    public static readonly SessionTokenSecurityPolicy DefaultSessionSecurity = new(
        Enforced: true,
        Session: null,
        Token: null,
        AllowBearerTokens: false,
        AllowSessionCookies: false,
        AllowJwtTokens: false,
        Notes: "Server never issues or recognizes session tokens, bearer authorization headers, or session cookies in preview mode.");

    public static readonly MutationSecurityPolicy DefaultMutationSecurity = new(
        Enforced: true,
        MutationsAllowed: false,
        SubscriptionsAllowed: false,
        AllowWriteTokens: false,
        CsrfSessionElevation: false,
        Notes: "Local GraphQL schema contains zero MutationType or SubscriptionType definitions. All mutation operations and state write tokens fail closed.");

    public PreviewValidationResult<PreviewDtiReadinessResult> GetPreviewDtiReadiness(
        string? scenario = null,
        string? monthlyIncomePaise = null,
        string? monthlyObligationsPaise = null)
    {
        var scenarioResult = ValidateDtiScenario(scenario);
        if (!scenarioResult.IsValid)
        {
            return FailureFrom<PreviewDtiReadinessResult>(scenarioResult.Error!);
        }

        var incomeResult = ValidateOptionalPaiseOverride(monthlyIncomePaise, "monthlyIncomePaise");
        if (!incomeResult.IsValid)
        {
            return FailureFrom<PreviewDtiReadinessResult>(incomeResult.Error!);
        }

        var obligationsResult = ValidateOptionalPaiseOverride(monthlyObligationsPaise, "monthlyObligationsPaise");
        if (!obligationsResult.IsValid)
        {
            return FailureFrom<PreviewDtiReadinessResult>(obligationsResult.Error!);
        }

        var selectedScenario = scenarioResult.Value!;
        var seed = DefaultDtiSeeds[selectedScenario];
        var effectiveIncome = incomeResult.Value ?? seed.MonthlyIncomePaise;
        var effectiveObligations = obligationsResult.Value ?? seed.MonthlyObligationsPaise;

        if (effectiveIncome is null || effectiveObligations is null)
        {
            return PreviewValidationResult<PreviewDtiReadinessResult>.Success(
                CreateUnavailableDtiResult(
                    selectedScenario,
                    effectiveIncome,
                    effectiveObligations,
                    PreviewFinancialHealthConstants.UnavailableReasonMissingInputs));
        }

        var income = BigInteger.Parse(effectiveIncome, CultureInfo.InvariantCulture);
        if (income == BigInteger.Zero)
        {
            return PreviewValidationResult<PreviewDtiReadinessResult>.Success(
                CreateUnavailableDtiResult(
                    selectedScenario,
                    effectiveIncome,
                    effectiveObligations,
                    PreviewFinancialHealthConstants.UnavailableReasonZeroIncome));
        }

        var obligations = BigInteger.Parse(effectiveObligations, CultureInfo.InvariantCulture);
        var dtiBasisPoints = ComputeBasisPointsHalfUp(obligations, income);
        var (band, bandLabel) = ClassifyDtiBand(dtiBasisPoints);

        return PreviewValidationResult<PreviewDtiReadinessResult>.Success(
            new PreviewDtiReadinessResult(
                Currency: PreviewFinancialHealthConstants.DefaultCurrency,
                Scenario: selectedScenario,
                MonthlyIncomePaise: effectiveIncome,
                MonthlyObligationsPaise: effectiveObligations,
                DtiBasisPoints: dtiBasisPoints,
                Band: band,
                BandLabel: bandLabel,
                IsAvailable: true,
                UnavailableReason: null,
                HealthyThresholdBps: PreviewFinancialHealthConstants.HealthyMaxExclusiveBps,
                ModerateUpperThresholdBps: PreviewFinancialHealthConstants.ModerateMaxInclusiveBps,
                IsSynthetic: true,
                IsVerifiedSource: false,
                IsReadOnlyPreview: true,
                ProvenanceStatus: PreviewFinancialHealthConstants.ProvenanceStatusSyntheticPreview,
                BoundaryNotice: PreviewFinancialHealthConstants.BoundaryNotice,
                RecommendationNotice: PreviewFinancialHealthConstants.DtiRecommendationNotice));
    }

    public PreviewValidationResult<PreviewEmergencyBufferResult> GetPreviewEmergencyBuffer(
        string? scenario = null,
        string? liquidReservePaise = null,
        string? monthlyEssentialPaise = null,
        int? targetMonths = null)
    {
        var scenarioResult = ValidateBufferScenario(scenario);
        if (!scenarioResult.IsValid)
        {
            return FailureFrom<PreviewEmergencyBufferResult>(scenarioResult.Error!);
        }

        var reserveResult = ValidateOptionalPaiseOverride(liquidReservePaise, "liquidReservePaise");
        if (!reserveResult.IsValid)
        {
            return FailureFrom<PreviewEmergencyBufferResult>(reserveResult.Error!);
        }

        var essentialsResult = ValidateOptionalPaiseOverride(monthlyEssentialPaise, "monthlyEssentialPaise");
        if (!essentialsResult.IsValid)
        {
            return FailureFrom<PreviewEmergencyBufferResult>(essentialsResult.Error!);
        }

        var targetMonthsResult = ValidateTargetMonths(targetMonths);
        if (!targetMonthsResult.IsValid)
        {
            return FailureFrom<PreviewEmergencyBufferResult>(targetMonthsResult.Error!);
        }

        var selectedScenario = scenarioResult.Value!;
        var effectiveTargetMonths = targetMonthsResult.Value;
        var seed = DefaultEmergencyBufferSeeds[selectedScenario];
        var effectiveReserve = reserveResult.Value ?? seed.LiquidReservePaise;
        var effectiveEssentials = essentialsResult.Value ?? seed.MonthlyEssentialPaise;

        if (effectiveReserve is null || effectiveEssentials is null)
        {
            return PreviewValidationResult<PreviewEmergencyBufferResult>.Success(
                CreateUnavailableBufferResult(
                    selectedScenario,
                    effectiveTargetMonths,
                    effectiveReserve,
                    effectiveEssentials,
                    PreviewFinancialHealthConstants.UnavailableReasonMissingInputs));
        }

        var essentials = BigInteger.Parse(effectiveEssentials, CultureInfo.InvariantCulture);
        if (essentials == BigInteger.Zero)
        {
            return PreviewValidationResult<PreviewEmergencyBufferResult>.Success(
                CreateUnavailableBufferResult(
                    selectedScenario,
                    effectiveTargetMonths,
                    effectiveReserve,
                    effectiveEssentials,
                    PreviewFinancialHealthConstants.UnavailableReasonZeroEssentialExpenses));
        }

        var reserve = BigInteger.Parse(effectiveReserve, CultureInfo.InvariantCulture);
        var targetBuffer = essentials * effectiveTargetMonths;
        var coverageMonthsTenths = ComputeCoverageMonthsTenthsHalfUp(reserve, essentials);

        BigInteger shortfall;
        BigInteger surplus;
        BigInteger shortfallOrSurplus;
        string bufferStatus;
        string statusLabel;

        if (reserve < targetBuffer)
        {
            shortfall = targetBuffer - reserve;
            surplus = BigInteger.Zero;
            shortfallOrSurplus = shortfall;
            bufferStatus = PreviewFinancialHealthConstants.BufferStatusShortfall;
            statusLabel = PreviewFinancialHealthConstants.StatusLabelShortfall;
        }
        else if (reserve == targetBuffer)
        {
            shortfall = BigInteger.Zero;
            surplus = BigInteger.Zero;
            shortfallOrSurplus = BigInteger.Zero;
            bufferStatus = PreviewFinancialHealthConstants.BufferStatusOnTarget;
            statusLabel = PreviewFinancialHealthConstants.StatusLabelOnTarget;
        }
        else
        {
            shortfall = BigInteger.Zero;
            surplus = reserve - targetBuffer;
            shortfallOrSurplus = surplus;
            bufferStatus = PreviewFinancialHealthConstants.BufferStatusSurplus;
            statusLabel = PreviewFinancialHealthConstants.StatusLabelSurplus;
        }

        return PreviewValidationResult<PreviewEmergencyBufferResult>.Success(
            new PreviewEmergencyBufferResult(
                Currency: PreviewFinancialHealthConstants.DefaultCurrency,
                Scenario: selectedScenario,
                TargetMonths: effectiveTargetMonths,
                LiquidReservePaise: effectiveReserve,
                MonthlyEssentialPaise: effectiveEssentials,
                TargetBufferPaise: targetBuffer.ToString(CultureInfo.InvariantCulture),
                ShortfallOrSurplusPaise: shortfallOrSurplus.ToString(CultureInfo.InvariantCulture),
                ShortfallPaise: shortfall.ToString(CultureInfo.InvariantCulture),
                SurplusPaise: surplus.ToString(CultureInfo.InvariantCulture),
                CoverageMonthsTenths: coverageMonthsTenths,
                BufferStatus: bufferStatus,
                StatusLabel: statusLabel,
                IsAvailable: true,
                UnavailableReason: null,
                IsSynthetic: true,
                IsVerifiedSource: false,
                IsReadOnlyPreview: true,
                ProvenanceStatus: PreviewFinancialHealthConstants.ProvenanceStatusSyntheticPreview,
                BoundaryNotice: PreviewFinancialHealthConstants.BoundaryNotice,
                RecommendationNotice: PreviewFinancialHealthConstants.BufferRecommendationNotice));
    }

    public PreviewValidationResult<string> ValidateDtiScenario(
        string? scenario,
        string fieldName = "scenario")
    {
        if (scenario is null)
        {
            return PreviewValidationResult<string>.Success(PreviewFinancialHealthConstants.DefaultDtiScenario);
        }

        if (!DefaultDtiSeeds.ContainsKey(scenario))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SCENARIO",
                "Scenario is not a supported preview scenario.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(scenario);
    }

    public PreviewValidationResult<string> ValidateBufferScenario(
        string? scenario,
        string fieldName = "scenario")
    {
        if (scenario is null)
        {
            return PreviewValidationResult<string>.Success(PreviewFinancialHealthConstants.DefaultBufferScenario);
        }

        if (!DefaultEmergencyBufferSeeds.ContainsKey(scenario))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SCENARIO",
                "Scenario is not a supported preview scenario.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(scenario);
    }

    public PreviewValidationResult<string?> ValidateOptionalPaiseOverride(
        string? paise,
        string fieldName) =>
        PreviewQueryValidation.ValidatePaise(paise, allowNull: true, fieldName: fieldName);

    public PreviewValidationResult<int> ValidateTargetMonths(
        int? targetMonths,
        string fieldName = "targetMonths")
    {
        var effective = targetMonths ?? PreviewFinancialHealthConstants.DefaultTargetMonths;
        if (effective < PreviewFinancialHealthConstants.MinTargetMonths
            || effective > PreviewFinancialHealthConstants.MaxTargetMonths)
        {
            return PreviewValidationResult<int>.Failure(
                "INVALID_TARGET_MONTHS",
                $"Target months must be an integer between {PreviewFinancialHealthConstants.MinTargetMonths} and {PreviewFinancialHealthConstants.MaxTargetMonths}.",
                fieldName);
        }

        return PreviewValidationResult<int>.Success(effective);
    }

    public static int ComputeBasisPointsHalfUp(BigInteger monthlyObligationsPaise, BigInteger monthlyIncomePaise)
    {
        var raw = (monthlyObligationsPaise * 10_000 + (monthlyIncomePaise / 2)) / monthlyIncomePaise;
        var clamped = BigInteger.Min(new BigInteger(PreviewFinancialHealthConstants.MaxBasisPoints), raw);
        return (int)clamped;
    }

    public static int ComputeCoverageMonthsTenthsHalfUp(BigInteger liquidReservePaise, BigInteger monthlyEssentialPaise)
    {
        var raw = (liquidReservePaise * 10 + (monthlyEssentialPaise / 2)) / monthlyEssentialPaise;
        var clamped = BigInteger.Min(new BigInteger(PreviewFinancialHealthConstants.MaxCoverageMonthsTenths), raw);
        return (int)clamped;
    }

    public static (string Band, string BandLabel) ClassifyDtiBand(int dtiBasisPoints)
    {
        if (dtiBasisPoints < PreviewFinancialHealthConstants.HealthyMaxExclusiveBps)
        {
            return (PreviewFinancialHealthConstants.BandHealthy, PreviewFinancialHealthConstants.BandLabelHealthy);
        }

        if (dtiBasisPoints <= PreviewFinancialHealthConstants.ModerateMaxInclusiveBps)
        {
            return (PreviewFinancialHealthConstants.BandModerate, PreviewFinancialHealthConstants.BandLabelModerate);
        }

        return (PreviewFinancialHealthConstants.BandStrained, PreviewFinancialHealthConstants.BandLabelStrained);
    }

    private static PreviewDtiReadinessResult CreateUnavailableDtiResult(
        string scenario,
        string? monthlyIncomePaise,
        string? monthlyObligationsPaise,
        string unavailableReason) => new(
        Currency: PreviewFinancialHealthConstants.DefaultCurrency,
        Scenario: scenario,
        MonthlyIncomePaise: monthlyIncomePaise,
        MonthlyObligationsPaise: monthlyObligationsPaise,
        DtiBasisPoints: null,
        Band: PreviewFinancialHealthConstants.BandUnavailable,
        BandLabel: PreviewFinancialHealthConstants.BandLabelUnavailable,
        IsAvailable: false,
        UnavailableReason: unavailableReason,
        HealthyThresholdBps: PreviewFinancialHealthConstants.HealthyMaxExclusiveBps,
        ModerateUpperThresholdBps: PreviewFinancialHealthConstants.ModerateMaxInclusiveBps,
        IsSynthetic: true,
        IsVerifiedSource: false,
        IsReadOnlyPreview: true,
        ProvenanceStatus: PreviewFinancialHealthConstants.ProvenanceStatusUnavailable,
        BoundaryNotice: PreviewFinancialHealthConstants.BoundaryNotice,
        RecommendationNotice: PreviewFinancialHealthConstants.DtiRecommendationNotice);

    private static PreviewEmergencyBufferResult CreateUnavailableBufferResult(
        string scenario,
        int targetMonths,
        string? liquidReservePaise,
        string? monthlyEssentialPaise,
        string unavailableReason) => new(
        Currency: PreviewFinancialHealthConstants.DefaultCurrency,
        Scenario: scenario,
        TargetMonths: targetMonths,
        LiquidReservePaise: liquidReservePaise,
        MonthlyEssentialPaise: monthlyEssentialPaise,
        TargetBufferPaise: null,
        ShortfallOrSurplusPaise: null,
        ShortfallPaise: null,
        SurplusPaise: null,
        CoverageMonthsTenths: null,
        BufferStatus: PreviewFinancialHealthConstants.BufferStatusUnavailable,
        StatusLabel: PreviewFinancialHealthConstants.StatusLabelUnavailable,
        IsAvailable: false,
        UnavailableReason: unavailableReason,
        IsSynthetic: true,
        IsVerifiedSource: false,
        IsReadOnlyPreview: true,
        ProvenanceStatus: PreviewFinancialHealthConstants.ProvenanceStatusUnavailable,
        BoundaryNotice: PreviewFinancialHealthConstants.BoundaryNotice,
        RecommendationNotice: PreviewFinancialHealthConstants.BufferRecommendationNotice);

    private static PreviewValidationResult<T> FailureFrom<T>(PreviewValidationError error) =>
        PreviewValidationResult<T>.Failure(error.Code, error.Message, error.Field);
}
