namespace DebtFree.Application;

using System.Globalization;
using System.Numerics;
using DebtFree.Domain;

/// <summary>
/// Pure BigInteger evaluator and validator for synthetic lump-sum principal impact
/// and debt consolidation breakeven projections.
/// Zero floating-point math, zero persistence, and zero token generation.
/// </summary>
public sealed class PreviewConsolidationBreakevenEvaluator
{
    private sealed class MutableDebtState
    {
        public MutableDebtState(SyntheticPayoffDebtSeed seed)
        {
            Id = seed.Id;
            Balance = BigInteger.Parse(seed.BalancePaise, CultureInfo.InvariantCulture);
            MinimumDue = BigInteger.Parse(seed.MinimumDuePaise, CultureInfo.InvariantCulture);
            AnnualRateBasisPoints = seed.AnnualRateBasisPoints;
        }

        public string Id { get; }
        public BigInteger Balance { get; set; }
        public BigInteger MinimumDue { get; }
        public int AnnualRateBasisPoints { get; }
        public BigInteger UnpaidInterest { get; set; }
    }

    public sealed record PortfolioSimulationResult(
        int Months,
        BigInteger TotalInterest,
        BigInteger AppliedLumpSum,
        BigInteger ExcessUnapplied,
        IReadOnlyList<BigInteger> CumulativeInterestByMonth);

    public sealed record ConsolidationAmortizationResult(
        int Months,
        BigInteger TotalInterest,
        bool PaidOff,
        IReadOnlyList<BigInteger> CumulativeInterestByMonth);

    public static readonly IReadOnlyDictionary<string, SyntheticLumpSumScenarioSeed> DefaultLumpSumSeeds =
        new Dictionary<string, SyntheticLumpSumScenarioSeed>(StringComparer.Ordinal)
        {
            [PreviewConsolidationBreakevenConstants.LumpSumScenarioSampleTargeted] = new(
                Scenario: PreviewConsolidationBreakevenConstants.LumpSumScenarioSampleTargeted,
                LumpSumPaise: "2500000",
                TargetBucketId: PreviewConsolidationBreakevenConstants.TargetBucketCreditCard,
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.LumpSumScenarioSamplePortfolio] = new(
                Scenario: PreviewConsolidationBreakevenConstants.LumpSumScenarioSamplePortfolio,
                LumpSumPaise: "4000000",
                TargetBucketId: null,
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.LumpSumScenarioZeroLumpSum] = new(
                Scenario: PreviewConsolidationBreakevenConstants.LumpSumScenarioZeroLumpSum,
                LumpSumPaise: "0",
                TargetBucketId: null,
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.LumpSumScenarioMissingInputs] = new(
                Scenario: PreviewConsolidationBreakevenConstants.LumpSumScenarioMissingInputs,
                LumpSumPaise: null,
                TargetBucketId: null,
                IsSynthetic: true,
                IsVerifiedSource: false)
        }.AsReadOnly();

    public static readonly IReadOnlyDictionary<string, SyntheticConsolidationScenarioSeed> DefaultConsolidationSeeds =
        new Dictionary<string, SyntheticConsolidationScenarioSeed>(StringComparer.Ordinal)
        {
            [PreviewConsolidationBreakevenConstants.ConsolidationScenarioSampleFavorable] = new(
                Scenario: PreviewConsolidationBreakevenConstants.ConsolidationScenarioSampleFavorable,
                ProposedAprBps: 1400,
                ProposedTermMonths: 18,
                ProcessingFeePaise: "250000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.ConsolidationScenarioSampleUnfavorableApr] = new(
                Scenario: PreviewConsolidationBreakevenConstants.ConsolidationScenarioSampleUnfavorableApr,
                ProposedAprBps: 2800,
                ProposedTermMonths: 18,
                ProcessingFeePaise: "250000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.ConsolidationScenarioSampleFeeHeavy] = new(
                Scenario: PreviewConsolidationBreakevenConstants.ConsolidationScenarioSampleFeeHeavy,
                ProposedAprBps: 1400,
                ProposedTermMonths: 18,
                ProcessingFeePaise: "1800000",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.ConsolidationScenarioZeroFee] = new(
                Scenario: PreviewConsolidationBreakevenConstants.ConsolidationScenarioZeroFee,
                ProposedAprBps: 1400,
                ProposedTermMonths: 18,
                ProcessingFeePaise: "0",
                IsSynthetic: true,
                IsVerifiedSource: false),
            [PreviewConsolidationBreakevenConstants.ConsolidationScenarioMissingInputs] = new(
                Scenario: PreviewConsolidationBreakevenConstants.ConsolidationScenarioMissingInputs,
                ProposedAprBps: null,
                ProposedTermMonths: null,
                ProcessingFeePaise: null,
                IsSynthetic: true,
                IsVerifiedSource: false)
        }.AsReadOnly();

    public static readonly SyntheticProvenanceInfo DefaultProvenance = new(
        IsSynthetic: true,
        IsVerifiedSource: false,
        ProvenanceStatus: PreviewConsolidationBreakevenConstants.ProvenanceStatusSyntheticPreview,
        IsReadOnlyPreview: true,
        Notes: "All lump-sum impact and consolidation breakeven previews operate exclusively on immutable in-memory synthetic fixtures or caller-supplied synthetic preview parameters. No real customer loans, cards, bank accounts, or external providers are modeled.");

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

    private static readonly HashSet<string> AllowedTargetBucketSet =
        new(PreviewConsolidationBreakevenConstants.AllowedTargetBuckets, StringComparer.Ordinal);

    public PreviewValidationResult<PreviewLumpSumImpactResult> EvaluateLumpSumImpact(
        string? scenario = null,
        string? lumpSumPaise = null,
        string? targetBucketId = null,
        string? strategy = null,
        string? referenceDate = null)
    {
        var scenarioResult = ValidateLumpSumScenario(scenario);
        if (!scenarioResult.IsValid)
        {
            return FailureFrom<PreviewLumpSumImpactResult>(scenarioResult.Error!);
        }

        var lumpSumResult = ValidateOptionalPaiseOverride(lumpSumPaise, "lumpSumPaise");
        if (!lumpSumResult.IsValid)
        {
            return FailureFrom<PreviewLumpSumImpactResult>(lumpSumResult.Error!);
        }

        var targetBucketResult = ValidateTargetBucketId(targetBucketId);
        if (!targetBucketResult.IsValid)
        {
            return FailureFrom<PreviewLumpSumImpactResult>(targetBucketResult.Error!);
        }

        var strategyResult = ValidateStrategy(strategy);
        if (!strategyResult.IsValid)
        {
            return FailureFrom<PreviewLumpSumImpactResult>(strategyResult.Error!);
        }

        var dateResult = ValidateReferenceDate(referenceDate);
        if (!dateResult.IsValid)
        {
            return FailureFrom<PreviewLumpSumImpactResult>(dateResult.Error!);
        }

        var selectedScenario = scenarioResult.Value!;
        var selectedStrategy = strategyResult.Value!;
        var selectedDate = dateResult.Value!;
        var seed = DefaultLumpSumSeeds[selectedScenario];

        var effectiveLumpSum = lumpSumResult.Value ?? seed.LumpSumPaise;
        var effectiveTargetBucket = targetBucketResult.Value ?? seed.TargetBucketId;

        if (effectiveLumpSum is null)
        {
            return PreviewValidationResult<PreviewLumpSumImpactResult>.Success(
                CreateUnavailableLumpSumResult(
                    selectedScenario,
                    selectedStrategy,
                    effectiveTargetBucket,
                    selectedDate));
        }

        var lumpSumAmount = BigInteger.Parse(effectiveLumpSum, CultureInfo.InvariantCulture);
        var baseline = SimulatePortfolio(
            PreviewPayoffStrategyRead.DefaultFixtureDebts,
            selectedStrategy,
            BigInteger.Zero,
            null);

        var revised = lumpSumAmount == BigInteger.Zero
            ? baseline
            : SimulatePortfolio(
                PreviewPayoffStrategyRead.DefaultFixtureDebts,
                selectedStrategy,
                lumpSumAmount,
                effectiveTargetBucket);

        var monthsSaved = Math.Max(0, baseline.Months - revised.Months);
        var interestSaved = BigInteger.Max(BigInteger.Zero, baseline.TotalInterest - revised.TotalInterest);

        return PreviewValidationResult<PreviewLumpSumImpactResult>.Success(
            new PreviewLumpSumImpactResult(
                Currency: PreviewConsolidationBreakevenConstants.DefaultCurrency,
                Scenario: selectedScenario,
                Strategy: selectedStrategy,
                TargetBucketId: effectiveTargetBucket,
                LumpSumPaise: effectiveLumpSum,
                AppliedLumpSumPaise: revised.AppliedLumpSum.ToString(CultureInfo.InvariantCulture),
                ExcessUnappliedPaise: revised.ExcessUnapplied.ToString(CultureInfo.InvariantCulture),
                ReferenceDate: selectedDate,
                BaselineMonthsRemaining: baseline.Months,
                BaselineTotalInterestPaise: baseline.TotalInterest.ToString(CultureInfo.InvariantCulture),
                RevisedMonthsRemaining: revised.Months,
                RevisedTotalInterestPaise: revised.TotalInterest.ToString(CultureInfo.InvariantCulture),
                MonthsSaved: monthsSaved,
                InterestSavedPaise: interestSaved.ToString(CultureInfo.InvariantCulture),
                IsAvailable: true,
                UnavailableReason: null,
                IsSynthetic: true,
                IsVerifiedSource: false,
                IsReadOnlyPreview: true,
                ProvenanceStatus: PreviewConsolidationBreakevenConstants.ProvenanceStatusSyntheticPreview,
                BoundaryNotice: PreviewConsolidationBreakevenConstants.BoundaryNotice,
                RecommendationNotice: PreviewConsolidationBreakevenConstants.LumpSumRecommendationNotice));
    }

    public PreviewValidationResult<PreviewConsolidationBreakevenResult> EvaluateConsolidationBreakeven(
        string? scenario = null,
        int? proposedAprBps = null,
        int? proposedTermMonths = null,
        string? processingFeePaise = null)
    {
        var scenarioResult = ValidateConsolidationScenario(scenario);
        if (!scenarioResult.IsValid)
        {
            return FailureFrom<PreviewConsolidationBreakevenResult>(scenarioResult.Error!);
        }

        var aprResult = ValidateProposedAprBps(proposedAprBps);
        if (!aprResult.IsValid)
        {
            return FailureFrom<PreviewConsolidationBreakevenResult>(aprResult.Error!);
        }

        var termResult = ValidateProposedTermMonths(proposedTermMonths);
        if (!termResult.IsValid)
        {
            return FailureFrom<PreviewConsolidationBreakevenResult>(termResult.Error!);
        }

        var feeResult = ValidateOptionalPaiseOverride(processingFeePaise, "processingFeePaise");
        if (!feeResult.IsValid)
        {
            return FailureFrom<PreviewConsolidationBreakevenResult>(feeResult.Error!);
        }

        var selectedScenario = scenarioResult.Value!;
        var seed = DefaultConsolidationSeeds[selectedScenario];

        var effectiveAprBps = aprResult.Value ?? seed.ProposedAprBps;
        var effectiveTermMonths = termResult.Value ?? seed.ProposedTermMonths;
        var effectiveFee = feeResult.Value ?? seed.ProcessingFeePaise;

        if (effectiveAprBps is null || effectiveTermMonths is null || effectiveFee is null)
        {
            return PreviewValidationResult<PreviewConsolidationBreakevenResult>.Success(
                CreateUnavailableConsolidationResult(
                    selectedScenario,
                    effectiveAprBps,
                    effectiveTermMonths,
                    effectiveFee));
        }

        var totalPrincipal = ComputeTotalPrincipal(PreviewPayoffStrategyRead.DefaultFixtureDebts);
        var currentWeightedAprBps = ComputeWeightedAprBpsHalfUp(PreviewPayoffStrategyRead.DefaultFixtureDebts);
        var baseline = SimulatePortfolio(
            PreviewPayoffStrategyRead.DefaultFixtureDebts,
            PreviewPayoffStrategyConstants.StrategyAvalanche,
            BigInteger.Zero,
            null);

        var aprValue = effectiveAprBps.Value;
        var termValue = effectiveTermMonths.Value;
        var feeAmount = BigInteger.Parse(effectiveFee, CultureInfo.InvariantCulture);

        var proposedInstallment = FindMinimumMonthlyInstallment(totalPrincipal, aprValue, termValue);
        var proposedAmortization = SimulateConsolidationAmortization(totalPrincipal, aprValue, proposedInstallment);
        var proposedTotalCost = proposedAmortization.TotalInterest + feeAmount;

        BigInteger netSavings;
        BigInteger netCost;
        BigInteger netSavingsOrCost;
        string netOutcome;

        if (baseline.TotalInterest > proposedTotalCost)
        {
            netOutcome = PreviewConsolidationBreakevenConstants.NetOutcomeNetSavings;
            netSavings = baseline.TotalInterest - proposedTotalCost;
            netCost = BigInteger.Zero;
            netSavingsOrCost = netSavings;
        }
        else if (proposedTotalCost > baseline.TotalInterest)
        {
            netOutcome = PreviewConsolidationBreakevenConstants.NetOutcomeNetCost;
            netSavings = BigInteger.Zero;
            netCost = proposedTotalCost - baseline.TotalInterest;
            netSavingsOrCost = netCost;
        }
        else
        {
            netOutcome = PreviewConsolidationBreakevenConstants.NetOutcomeBreakEven;
            netSavings = BigInteger.Zero;
            netCost = BigInteger.Zero;
            netSavingsOrCost = BigInteger.Zero;
        }

        var isHigherAprWarning = aprValue > currentWeightedAprBps;
        var isFavorable = string.Equals(
                              netOutcome,
                              PreviewConsolidationBreakevenConstants.NetOutcomeNetSavings,
                              StringComparison.Ordinal)
                          && !isHigherAprWarning;

        int? breakevenMonths = null;
        if (isFavorable)
        {
            breakevenMonths = ComputeBreakevenMonths(
                baseline.Months,
                baseline.TotalInterest,
                baseline.CumulativeInterestByMonth,
                termValue,
                proposedAmortization.TotalInterest,
                proposedAmortization.CumulativeInterestByMonth,
                feeAmount);
        }

        return PreviewValidationResult<PreviewConsolidationBreakevenResult>.Success(
            new PreviewConsolidationBreakevenResult(
                Currency: PreviewConsolidationBreakevenConstants.DefaultCurrency,
                Scenario: selectedScenario,
                TotalPrincipalPaise: totalPrincipal.ToString(CultureInfo.InvariantCulture),
                CurrentWeightedAprBps: currentWeightedAprBps,
                CurrentBaselineMonths: baseline.Months,
                CurrentTotalInterestPaise: baseline.TotalInterest.ToString(CultureInfo.InvariantCulture),
                ProposedAprBps: aprValue,
                ProposedTermMonths: termValue,
                ProcessingFeePaise: effectiveFee,
                ProposedMonthlyInstallmentPaise: proposedInstallment.ToString(CultureInfo.InvariantCulture),
                ProposedTotalInterestPaise: proposedAmortization.TotalInterest.ToString(CultureInfo.InvariantCulture),
                ProposedTotalCostPaise: proposedTotalCost.ToString(CultureInfo.InvariantCulture),
                NetSavingsOrCostPaise: netSavingsOrCost.ToString(CultureInfo.InvariantCulture),
                NetSavingsPaise: netSavings.ToString(CultureInfo.InvariantCulture),
                NetCostPaise: netCost.ToString(CultureInfo.InvariantCulture),
                NetOutcome: netOutcome,
                BreakevenMonths: breakevenMonths,
                IsFavorable: isFavorable,
                IsHigherAprWarning: isHigherAprWarning,
                IsAvailable: true,
                UnavailableReason: null,
                IsSynthetic: true,
                IsVerifiedSource: false,
                IsReadOnlyPreview: true,
                ProvenanceStatus: PreviewConsolidationBreakevenConstants.ProvenanceStatusSyntheticPreview,
                BoundaryNotice: PreviewConsolidationBreakevenConstants.BoundaryNotice,
                RecommendationNotice: PreviewConsolidationBreakevenConstants.ConsolidationRecommendationNotice,
                NonAdviceNotice: PreviewConsolidationBreakevenConstants.NonAdviceNotice));
    }

    public PreviewValidationResult<string> ValidateLumpSumScenario(
        string? scenario,
        string fieldName = "scenario")
    {
        if (scenario is null)
        {
            return PreviewValidationResult<string>.Success(
                PreviewConsolidationBreakevenConstants.DefaultLumpSumScenario);
        }

        if (!DefaultLumpSumSeeds.ContainsKey(scenario))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SCENARIO",
                "Scenario is not a supported preview scenario.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(scenario);
    }

    public PreviewValidationResult<string> ValidateConsolidationScenario(
        string? scenario,
        string fieldName = "scenario")
    {
        if (scenario is null)
        {
            return PreviewValidationResult<string>.Success(
                PreviewConsolidationBreakevenConstants.DefaultConsolidationScenario);
        }

        if (!DefaultConsolidationSeeds.ContainsKey(scenario))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SCENARIO",
                "Scenario is not a supported preview scenario.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(scenario);
    }

    public PreviewValidationResult<string> ValidateStrategy(
        string? strategy,
        string fieldName = "strategy")
    {
        if (strategy is null)
        {
            return PreviewValidationResult<string>.Success(
                PreviewConsolidationBreakevenConstants.DefaultLumpSumStrategy);
        }

        if (!PreviewPayoffStrategyConstants.AllowedStrategies.Contains(strategy, StringComparer.Ordinal))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_STRATEGY",
                "Strategy must be one of: snowball, avalanche.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(strategy);
    }

    public PreviewValidationResult<string?> ValidateTargetBucketId(
        string? targetBucketId,
        string fieldName = "targetBucketId")
    {
        if (targetBucketId is null)
        {
            return PreviewValidationResult<string?>.Success(null);
        }

        if (!AllowedTargetBucketSet.Contains(targetBucketId))
        {
            return PreviewValidationResult<string?>.Failure(
                "UNKNOWN_TARGET_BUCKET",
                "Target bucket identifier does not match a known synthetic preview fixture bucket.",
                fieldName);
        }

        return PreviewValidationResult<string?>.Success(targetBucketId);
    }

    public PreviewValidationResult<string?> ValidateOptionalPaiseOverride(
        string? paise,
        string fieldName) =>
        PreviewQueryValidation.ValidatePaise(paise, allowNull: true, fieldName: fieldName);

    public PreviewValidationResult<string> ValidateReferenceDate(
        string? referenceDate,
        string fieldName = "referenceDate")
    {
        if (referenceDate is null)
        {
            return PreviewValidationResult<string>.Success(
                PreviewConsolidationBreakevenConstants.DefaultReferenceDate);
        }

        var parsed = PreviewQueryValidation.TryParseSafeCalendarDate(referenceDate);
        if (parsed is null)
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_CALENDAR_DATE",
                "Reference date must be a valid calendar date in YYYY-MM-DD format (year 1900..2100).",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(
            parsed.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    public PreviewValidationResult<int?> ValidateProposedAprBps(
        int? proposedAprBps,
        string fieldName = "proposedAprBps")
    {
        if (proposedAprBps is null)
        {
            return PreviewValidationResult<int?>.Success(null);
        }

        if (proposedAprBps < PreviewConsolidationBreakevenConstants.MinAprBps
            || proposedAprBps > PreviewConsolidationBreakevenConstants.MaxAprBps)
        {
            return PreviewValidationResult<int?>.Failure(
                "INVALID_APR_BPS",
                "Proposed APR in basis points must be an integer between 0 and 10000.",
                fieldName);
        }

        return PreviewValidationResult<int?>.Success(proposedAprBps);
    }

    public PreviewValidationResult<int?> ValidateProposedTermMonths(
        int? proposedTermMonths,
        string fieldName = "proposedTermMonths")
    {
        if (proposedTermMonths is null)
        {
            return PreviewValidationResult<int?>.Success(null);
        }

        if (proposedTermMonths < PreviewConsolidationBreakevenConstants.MinTermMonths
            || proposedTermMonths > PreviewConsolidationBreakevenConstants.MaxTermMonths)
        {
            return PreviewValidationResult<int?>.Failure(
                "INVALID_TERM_MONTHS",
                "Proposed term in months must be an integer between 1 and 360.",
                fieldName);
        }

        return PreviewValidationResult<int?>.Success(proposedTermMonths);
    }

    public static BigInteger ComputeTotalPrincipal(IReadOnlyList<SyntheticPayoffDebtSeed> seeds)
    {
        var total = BigInteger.Zero;
        foreach (var seed in seeds)
        {
            total += BigInteger.Parse(seed.BalancePaise, CultureInfo.InvariantCulture);
        }

        return total;
    }

    public static int ComputeWeightedAprBpsHalfUp(IReadOnlyList<SyntheticPayoffDebtSeed> seeds)
    {
        var weightedSum = BigInteger.Zero;
        var totalPrincipal = BigInteger.Zero;

        foreach (var seed in seeds)
        {
            var balance = BigInteger.Parse(seed.BalancePaise, CultureInfo.InvariantCulture);
            weightedSum += balance * seed.AnnualRateBasisPoints;
            totalPrincipal += balance;
        }

        if (totalPrincipal <= BigInteger.Zero)
        {
            return 0;
        }

        var rounded = (weightedSum + (totalPrincipal / 2)) / totalPrincipal;
        var clamped = BigInteger.Min(new BigInteger(PreviewConsolidationBreakevenConstants.MaxAprBps), rounded);
        return (int)clamped;
    }

    public static BigInteger ComputeMonthlyInterestHalfUp(BigInteger balancePaise, int annualRateBasisPoints)
    {
        if (balancePaise <= BigInteger.Zero || annualRateBasisPoints <= 0)
        {
            return BigInteger.Zero;
        }

        return (balancePaise * annualRateBasisPoints + 60_000) / 120_000;
    }

    public static BigInteger FindMinimumMonthlyInstallment(
        BigInteger principalPaise,
        int annualRateBasisPoints,
        int termMonths)
    {
        if (principalPaise <= BigInteger.Zero)
        {
            return BigInteger.Zero;
        }

        var lo = BigInteger.One;
        var hi = principalPaise + ComputeMonthlyInterestHalfUp(principalPaise, annualRateBasisPoints);

        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            var simulation = SimulateConsolidationAmortization(principalPaise, annualRateBasisPoints, mid);
            if (simulation.PaidOff && simulation.Months <= termMonths)
            {
                hi = mid;
            }
            else
            {
                lo = mid + BigInteger.One;
            }
        }

        return lo;
    }

    public static ConsolidationAmortizationResult SimulateConsolidationAmortization(
        BigInteger principalPaise,
        int annualRateBasisPoints,
        BigInteger monthlyInstallmentPaise)
    {
        var balance = principalPaise;
        var months = 0;
        var totalInterest = BigInteger.Zero;
        var cumulativeInterest = new List<BigInteger>();

        while (balance > BigInteger.Zero
               && months < PreviewConsolidationBreakevenConstants.MaxSimulationMonths)
        {
            months++;
            var interest = ComputeMonthlyInterestHalfUp(balance, annualRateBasisPoints);
            var payment = BigInteger.Min(balance + interest, monthlyInstallmentPaise);
            var paidInterest = BigInteger.Min(payment, interest);
            var paidPrincipal = BigInteger.Min(payment - paidInterest, balance);

            balance -= paidPrincipal;
            totalInterest += paidInterest;
            cumulativeInterest.Add(totalInterest);

            if (paidPrincipal == BigInteger.Zero && payment <= interest)
            {
                break;
            }
        }

        return new ConsolidationAmortizationResult(
            Months: months,
            TotalInterest: totalInterest,
            PaidOff: balance == BigInteger.Zero,
            CumulativeInterestByMonth: Array.AsReadOnly(cumulativeInterest.ToArray()));
    }

    public static PortfolioSimulationResult SimulatePortfolio(
        IReadOnlyList<SyntheticPayoffDebtSeed> seeds,
        string strategy,
        BigInteger lumpSumPaise,
        string? targetBucketId)
    {
        var debts = seeds.Select(seed => new MutableDebtState(seed)).ToArray();

        var baseBudget = BigInteger.Zero;
        foreach (var debt in debts)
        {
            baseBudget += debt.MinimumDue;
        }

        var appliedLumpSum = BigInteger.Zero;
        if (lumpSumPaise > BigInteger.Zero)
        {
            if (targetBucketId is not null)
            {
                var target = debts.Single(d => string.Equals(d.Id, targetBucketId, StringComparison.Ordinal));
                var applied = BigInteger.Min(target.Balance, lumpSumPaise);
                target.Balance -= applied;
                appliedLumpSum += applied;
            }
            else
            {
                var sortedDebts = debts.ToList();
                sortedDebts.Sort((a, b) => CompareDebts(a, b, strategy));
                var remainingLumpSum = lumpSumPaise;
                foreach (var debt in sortedDebts)
                {
                    if (remainingLumpSum <= BigInteger.Zero)
                    {
                        break;
                    }

                    var applied = BigInteger.Min(debt.Balance, remainingLumpSum);
                    debt.Balance -= applied;
                    appliedLumpSum += applied;
                    remainingLumpSum -= applied;
                }
            }
        }

        var excessUnapplied = lumpSumPaise - appliedLumpSum;
        var monthNumber = 0;
        var totalInterest = BigInteger.Zero;
        var cumulativeInterest = new List<BigInteger>();

        while (debts.Any(d => d.Balance > BigInteger.Zero)
               && monthNumber < PreviewConsolidationBreakevenConstants.MaxSimulationMonths)
        {
            monthNumber++;
            var remainingBudget = baseBudget;
            var monthInterest = BigInteger.Zero;

            foreach (var debt in debts)
            {
                debt.UnpaidInterest = ComputeMonthlyInterestHalfUp(debt.Balance, debt.AnnualRateBasisPoints);
            }

            foreach (var debt in debts)
            {
                if (debt.Balance == BigInteger.Zero && debt.UnpaidInterest == BigInteger.Zero)
                {
                    continue;
                }

                var payoffAmount = debt.Balance + debt.UnpaidInterest;
                var payment = BigInteger.Min(debt.MinimumDue, BigInteger.Min(payoffAmount, remainingBudget));
                var (paidInterest, paidPrincipal) = ApplyPayment(debt, payment);
                remainingBudget -= paidInterest + paidPrincipal;
                monthInterest += paidInterest;
            }

            var activeDebts = debts
                .Where(d => d.Balance > BigInteger.Zero || d.UnpaidInterest > BigInteger.Zero)
                .ToList();
            activeDebts.Sort((a, b) => CompareDebts(a, b, strategy));

            foreach (var debt in activeDebts)
            {
                if (remainingBudget <= BigInteger.Zero)
                {
                    break;
                }

                var payoffAmount = debt.Balance + debt.UnpaidInterest;
                var payment = BigInteger.Min(payoffAmount, remainingBudget);
                var (paidInterest, paidPrincipal) = ApplyPayment(debt, payment);
                remainingBudget -= paidInterest + paidPrincipal;
                monthInterest += paidInterest;
            }

            totalInterest += monthInterest;
            cumulativeInterest.Add(totalInterest);
        }

        return new PortfolioSimulationResult(
            Months: monthNumber,
            TotalInterest: totalInterest,
            AppliedLumpSum: appliedLumpSum,
            ExcessUnapplied: excessUnapplied,
            CumulativeInterestByMonth: Array.AsReadOnly(cumulativeInterest.ToArray()));
    }

    private static int? ComputeBreakevenMonths(
        int baselineMonths,
        BigInteger baselineTotalInterest,
        IReadOnlyList<BigInteger> baselineCumulativeInterest,
        int proposedTermMonths,
        BigInteger proposedTotalInterest,
        IReadOnlyList<BigInteger> proposedCumulativeInterest,
        BigInteger processingFeePaise)
    {
        if (processingFeePaise == BigInteger.Zero)
        {
            return 1;
        }

        var horizon = Math.Max(baselineMonths, proposedTermMonths);
        for (var month = 1; month <= horizon; month++)
        {
            var baselineCum = month <= baselineCumulativeInterest.Count
                ? baselineCumulativeInterest[month - 1]
                : baselineTotalInterest;
            var proposedCum = month <= proposedCumulativeInterest.Count
                ? proposedCumulativeInterest[month - 1]
                : proposedTotalInterest;

            if (baselineCum - proposedCum >= processingFeePaise)
            {
                return month;
            }
        }

        return null;
    }

    private static (BigInteger InterestPaid, BigInteger PrincipalPaid) ApplyPayment(
        MutableDebtState debt,
        BigInteger payment)
    {
        if (payment <= BigInteger.Zero)
        {
            return (BigInteger.Zero, BigInteger.Zero);
        }

        var interestPaid = BigInteger.Min(payment, debt.UnpaidInterest);
        var principalPaid = BigInteger.Min(payment - interestPaid, debt.Balance);

        debt.UnpaidInterest -= interestPaid;
        debt.Balance -= principalPaid;

        return (interestPaid, principalPaid);
    }

    private static int CompareDebts(MutableDebtState a, MutableDebtState b, string strategy)
    {
        if (string.Equals(strategy, PreviewPayoffStrategyConstants.StrategyAvalanche, StringComparison.Ordinal))
        {
            var aprCompare = b.AnnualRateBasisPoints.CompareTo(a.AnnualRateBasisPoints);
            if (aprCompare != 0)
            {
                return aprCompare;
            }

            var balanceCompare = a.Balance.CompareTo(b.Balance);
            if (balanceCompare != 0)
            {
                return balanceCompare;
            }

            return string.CompareOrdinal(a.Id, b.Id);
        }

        var snowballBalanceCompare = a.Balance.CompareTo(b.Balance);
        if (snowballBalanceCompare != 0)
        {
            return snowballBalanceCompare;
        }

        var snowballAprCompare = b.AnnualRateBasisPoints.CompareTo(a.AnnualRateBasisPoints);
        if (snowballAprCompare != 0)
        {
            return snowballAprCompare;
        }

        return string.CompareOrdinal(a.Id, b.Id);
    }

    private static PreviewLumpSumImpactResult CreateUnavailableLumpSumResult(
        string scenario,
        string strategy,
        string? targetBucketId,
        string referenceDate) => new(
        Currency: PreviewConsolidationBreakevenConstants.DefaultCurrency,
        Scenario: scenario,
        Strategy: strategy,
        TargetBucketId: targetBucketId,
        LumpSumPaise: null,
        AppliedLumpSumPaise: null,
        ExcessUnappliedPaise: null,
        ReferenceDate: referenceDate,
        BaselineMonthsRemaining: null,
        BaselineTotalInterestPaise: null,
        RevisedMonthsRemaining: null,
        RevisedTotalInterestPaise: null,
        MonthsSaved: null,
        InterestSavedPaise: null,
        IsAvailable: false,
        UnavailableReason: PreviewConsolidationBreakevenConstants.UnavailableReasonMissingInputs,
        IsSynthetic: true,
        IsVerifiedSource: false,
        IsReadOnlyPreview: true,
        ProvenanceStatus: PreviewConsolidationBreakevenConstants.ProvenanceStatusUnavailable,
        BoundaryNotice: PreviewConsolidationBreakevenConstants.BoundaryNotice,
        RecommendationNotice: PreviewConsolidationBreakevenConstants.LumpSumRecommendationNotice);

    private static PreviewConsolidationBreakevenResult CreateUnavailableConsolidationResult(
        string scenario,
        int? proposedAprBps,
        int? proposedTermMonths,
        string? processingFeePaise) => new(
        Currency: PreviewConsolidationBreakevenConstants.DefaultCurrency,
        Scenario: scenario,
        TotalPrincipalPaise: null,
        CurrentWeightedAprBps: null,
        CurrentBaselineMonths: null,
        CurrentTotalInterestPaise: null,
        ProposedAprBps: proposedAprBps,
        ProposedTermMonths: proposedTermMonths,
        ProcessingFeePaise: processingFeePaise,
        ProposedMonthlyInstallmentPaise: null,
        ProposedTotalInterestPaise: null,
        ProposedTotalCostPaise: null,
        NetSavingsOrCostPaise: null,
        NetSavingsPaise: null,
        NetCostPaise: null,
        NetOutcome: PreviewConsolidationBreakevenConstants.NetOutcomeUnavailable,
        BreakevenMonths: null,
        IsFavorable: false,
        IsHigherAprWarning: false,
        IsAvailable: false,
        UnavailableReason: PreviewConsolidationBreakevenConstants.UnavailableReasonMissingInputs,
        IsSynthetic: true,
        IsVerifiedSource: false,
        IsReadOnlyPreview: true,
        ProvenanceStatus: PreviewConsolidationBreakevenConstants.ProvenanceStatusUnavailable,
        BoundaryNotice: PreviewConsolidationBreakevenConstants.BoundaryNotice,
        RecommendationNotice: PreviewConsolidationBreakevenConstants.ConsolidationRecommendationNotice,
        NonAdviceNotice: PreviewConsolidationBreakevenConstants.NonAdviceNotice);

    private static PreviewValidationResult<T> FailureFrom<T>(PreviewValidationError error) =>
        PreviewValidationResult<T>.Failure(error.Code, error.Message, error.Field);
}
