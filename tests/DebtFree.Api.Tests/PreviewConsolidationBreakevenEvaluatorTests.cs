namespace DebtFree.Api.Tests;

using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewConsolidationBreakevenEvaluatorTests
{
    private static readonly Regex ComputedPaiseRegex = new("^(0|[1-9][0-9]{0,19})$", RegexOptions.Compiled);

    private readonly PreviewConsolidationBreakevenEvaluator _evaluator = new();

    [Fact]
    public void ImmutableConstantsAndSeeds_MatchContractAndRejectMutation()
    {
        Assert.Equal("INR", PreviewConsolidationBreakevenConstants.DefaultCurrency);
        Assert.Equal("2026-11-18", PreviewConsolidationBreakevenConstants.DefaultReferenceDate);
        Assert.Equal("Not bank-verified", PreviewConsolidationBreakevenConstants.VerificationStatus);
        Assert.Equal("synthetic_preview", PreviewConsolidationBreakevenConstants.ProvenanceStatusSyntheticPreview);
        Assert.Equal("unavailable", PreviewConsolidationBreakevenConstants.ProvenanceStatusUnavailable);
        Assert.Equal(0, PreviewConsolidationBreakevenConstants.MinAprBps);
        Assert.Equal(10_000, PreviewConsolidationBreakevenConstants.MaxAprBps);
        Assert.Equal(1, PreviewConsolidationBreakevenConstants.MinTermMonths);
        Assert.Equal(360, PreviewConsolidationBreakevenConstants.MaxTermMonths);
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], PreviewConsolidationBreakevenConstants.PreservedDeliveryGates);

        Assert.Equal(
            ["sample_targeted", "sample_portfolio", "zero_lump_sum", "missing_inputs"],
            PreviewConsolidationBreakevenConstants.AllowedLumpSumScenarios);
        Assert.Equal(
            ["fixture-personal-micro", "fixture-credit-card", "fixture-consumer-line"],
            PreviewConsolidationBreakevenConstants.AllowedTargetBuckets);
        Assert.Equal(
            ["sample_favorable", "sample_unfavorable_apr", "sample_fee_heavy", "zero_fee", "missing_inputs"],
            PreviewConsolidationBreakevenConstants.AllowedConsolidationScenarios);
        Assert.Equal(
            ["unavailable", "net_savings", "net_cost", "break_even"],
            PreviewConsolidationBreakevenConstants.AllowedNetOutcomes);

        Assert.Equal(4, PreviewConsolidationBreakevenEvaluator.DefaultLumpSumSeeds.Count);
        Assert.Equal(5, PreviewConsolidationBreakevenEvaluator.DefaultConsolidationSeeds.Count);

        foreach (var seed in PreviewConsolidationBreakevenEvaluator.DefaultLumpSumSeeds.Values)
        {
            Assert.True(seed.IsSynthetic);
            Assert.False(seed.IsVerifiedSource);
        }

        foreach (var seed in PreviewConsolidationBreakevenEvaluator.DefaultConsolidationSeeds.Values)
        {
            Assert.True(seed.IsSynthetic);
            Assert.False(seed.IsVerifiedSource);
        }

        Assert.True(PreviewQueryValidation.IsProviderNeutral(PreviewConsolidationBreakevenConstants.BoundaryNotice));
        Assert.True(PreviewQueryValidation.IsProviderNeutral(PreviewConsolidationBreakevenConstants.LumpSumRecommendationNotice));
        Assert.True(PreviewQueryValidation.IsProviderNeutral(PreviewConsolidationBreakevenConstants.ConsolidationRecommendationNotice));
        Assert.True(PreviewQueryValidation.IsProviderNeutral(PreviewConsolidationBreakevenConstants.NonAdviceNotice));

        Assert.True(PreviewConsolidationBreakevenEvaluator.DefaultProvenance.IsSynthetic);
        Assert.False(PreviewConsolidationBreakevenEvaluator.DefaultProvenance.IsVerifiedSource);
        Assert.True(PreviewConsolidationBreakevenEvaluator.DefaultProvenance.IsReadOnlyPreview);
        Assert.False(PreviewConsolidationBreakevenEvaluator.DefaultSessionSecurity.AllowBearerTokens);
        Assert.False(PreviewConsolidationBreakevenEvaluator.DefaultSessionSecurity.AllowSessionCookies);
        Assert.False(PreviewConsolidationBreakevenEvaluator.DefaultSessionSecurity.AllowJwtTokens);
        Assert.Null(PreviewConsolidationBreakevenEvaluator.DefaultSessionSecurity.Session);
        Assert.Null(PreviewConsolidationBreakevenEvaluator.DefaultSessionSecurity.Token);
        Assert.False(PreviewConsolidationBreakevenEvaluator.DefaultMutationSecurity.MutationsAllowed);
        Assert.False(PreviewConsolidationBreakevenEvaluator.DefaultMutationSecurity.SubscriptionsAllowed);

        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewConsolidationBreakevenConstants.AllowedLumpSumScenarios)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewConsolidationBreakevenConstants.AllowedTargetBuckets)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewConsolidationBreakevenConstants.AllowedConsolidationScenarios)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewConsolidationBreakevenConstants.AllowedNetOutcomes)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewConsolidationBreakevenConstants.PreservedDeliveryGates)[0] = "APPROVED");
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, SyntheticLumpSumScenarioSeed>)PreviewConsolidationBreakevenEvaluator.DefaultLumpSumSeeds).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, SyntheticConsolidationScenarioSeed>)PreviewConsolidationBreakevenEvaluator.DefaultConsolidationSeeds).Clear());
    }

    [Fact]
    public void EvaluateLumpSumImpact_SampleTargetedDefault_MatchesExactContractFixture()
    {
        var result = _evaluator.EvaluateLumpSumImpact();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);

        var impact = result.Value!;
        Assert.Equal("INR", impact.Currency);
        Assert.Equal("sample_targeted", impact.Scenario);
        Assert.Equal("avalanche", impact.Strategy);
        Assert.Equal("fixture-credit-card", impact.TargetBucketId);
        Assert.Equal("2500000", impact.LumpSumPaise);
        Assert.Equal("2500000", impact.AppliedLumpSumPaise);
        Assert.Equal("0", impact.ExcessUnappliedPaise);
        Assert.Equal("2026-11-18", impact.ReferenceDate);
        Assert.Equal(17, impact.BaselineMonthsRemaining);
        Assert.Equal("2963693", impact.BaselineTotalInterestPaise);
        Assert.Equal(13, impact.RevisedMonthsRemaining);
        Assert.Equal("1284403", impact.RevisedTotalInterestPaise);
        Assert.Equal(4, impact.MonthsSaved);
        Assert.Equal("1679290", impact.InterestSavedPaise);
        Assert.True(impact.IsAvailable);
        Assert.Null(impact.UnavailableReason);
        Assert.True(impact.IsSynthetic);
        Assert.False(impact.IsVerifiedSource);
        Assert.True(impact.IsReadOnlyPreview);
        Assert.Equal("synthetic_preview", impact.ProvenanceStatus);
        Assert.Equal(PreviewConsolidationBreakevenConstants.BoundaryNotice, impact.BoundaryNotice);
        Assert.Equal(PreviewConsolidationBreakevenConstants.LumpSumRecommendationNotice, impact.RecommendationNotice);
    }

    [Theory]
    [InlineData("avalanche", 17, "2963693", 11, "740127", 6, "2223566")]
    [InlineData("snowball", 17, "2981930", 12, "1337508", 5, "1644422")]
    public void EvaluateLumpSumImpact_SamplePortfolioAcrossStrategies_ComputesExactBigIntegerDeltas(
        string strategy,
        int expectedBaselineMonths,
        string expectedBaselineInterest,
        int expectedRevisedMonths,
        string expectedRevisedInterest,
        int expectedMonthsSaved,
        string expectedInterestSaved)
    {
        var result = _evaluator.EvaluateLumpSumImpact(
            scenario: "sample_portfolio",
            strategy: strategy);

        Assert.True(result.IsValid);
        var impact = result.Value!;
        Assert.Null(impact.TargetBucketId);
        Assert.Equal("4000000", impact.LumpSumPaise);
        Assert.Equal("4000000", impact.AppliedLumpSumPaise);
        Assert.Equal("0", impact.ExcessUnappliedPaise);
        Assert.Equal(expectedBaselineMonths, impact.BaselineMonthsRemaining);
        Assert.Equal(expectedBaselineInterest, impact.BaselineTotalInterestPaise);
        Assert.Equal(expectedRevisedMonths, impact.RevisedMonthsRemaining);
        Assert.Equal(expectedRevisedInterest, impact.RevisedTotalInterestPaise);
        Assert.Equal(expectedMonthsSaved, impact.MonthsSaved);
        Assert.Equal(expectedInterestSaved, impact.InterestSavedPaise);
        Assert.True(impact.IsAvailable);
        Assert.Equal("synthetic_preview", impact.ProvenanceStatus);
    }

    [Fact]
    public void EvaluateLumpSumImpact_Max18DigitLumpSum_ClampsAppliedPrincipalAndPreservesExactExcess()
    {
        const string max18DigitPaise = PreviewContractConstants.MaxValuePaise;

        var targeted = _evaluator.EvaluateLumpSumImpact(
            scenario: "sample_targeted",
            lumpSumPaise: max18DigitPaise,
            targetBucketId: "fixture-credit-card");
        Assert.True(targeted.IsValid);
        var targetedVal = targeted.Value!;
        Assert.Equal(max18DigitPaise, targetedVal.LumpSumPaise);
        Assert.Equal("5000000", targetedVal.AppliedLumpSumPaise);
        Assert.Equal((BigInteger.Parse(max18DigitPaise, CultureInfo.InvariantCulture) - 5_000_000).ToString(CultureInfo.InvariantCulture), targetedVal.ExcessUnappliedPaise);
        Assert.Equal(10, targetedVal.RevisedMonthsRemaining);
        Assert.Equal("539536", targetedVal.RevisedTotalInterestPaise);
        Assert.Equal(7, targetedVal.MonthsSaved);
        Assert.Equal("2424157", targetedVal.InterestSavedPaise);

        var portfolio = _evaluator.EvaluateLumpSumImpact(
            scenario: "sample_portfolio",
            lumpSumPaise: max18DigitPaise);
        Assert.True(portfolio.IsValid);
        var portfolioVal = portfolio.Value!;
        Assert.Equal("14000000", portfolioVal.AppliedLumpSumPaise);
        Assert.Equal((BigInteger.Parse(max18DigitPaise, CultureInfo.InvariantCulture) - 14_000_000).ToString(CultureInfo.InvariantCulture), portfolioVal.ExcessUnappliedPaise);
        Assert.Equal(0, portfolioVal.RevisedMonthsRemaining);
        Assert.Equal("0", portfolioVal.RevisedTotalInterestPaise);
        Assert.Equal(17, portfolioVal.MonthsSaved);
        Assert.Equal("2963693", portfolioVal.InterestSavedPaise);
    }

    [Fact]
    public void EvaluateLumpSumImpact_ZeroVsMissingInputs_RemainsStrictlySeparated()
    {
        var zeroResult = _evaluator.EvaluateLumpSumImpact(scenario: "zero_lump_sum");
        Assert.True(zeroResult.IsValid);
        var zero = zeroResult.Value!;
        Assert.Equal("0", zero.LumpSumPaise);
        Assert.Equal("0", zero.AppliedLumpSumPaise);
        Assert.Equal("0", zero.ExcessUnappliedPaise);
        Assert.Equal(17, zero.BaselineMonthsRemaining);
        Assert.Equal("2963693", zero.BaselineTotalInterestPaise);
        Assert.Equal(17, zero.RevisedMonthsRemaining);
        Assert.Equal("2963693", zero.RevisedTotalInterestPaise);
        Assert.Equal(0, zero.MonthsSaved);
        Assert.Equal("0", zero.InterestSavedPaise);
        Assert.True(zero.IsAvailable);
        Assert.Null(zero.UnavailableReason);
        Assert.Equal("synthetic_preview", zero.ProvenanceStatus);

        var missingResult = _evaluator.EvaluateLumpSumImpact(scenario: "missing_inputs");
        Assert.True(missingResult.IsValid);
        var missing = missingResult.Value!;
        Assert.Equal("missing_inputs", missing.Scenario);
        Assert.Null(missing.LumpSumPaise);
        Assert.Null(missing.AppliedLumpSumPaise);
        Assert.Null(missing.ExcessUnappliedPaise);
        Assert.Null(missing.BaselineMonthsRemaining);
        Assert.Null(missing.BaselineTotalInterestPaise);
        Assert.Null(missing.RevisedMonthsRemaining);
        Assert.Null(missing.RevisedTotalInterestPaise);
        Assert.Null(missing.MonthsSaved);
        Assert.Null(missing.InterestSavedPaise);
        Assert.False(missing.IsAvailable);
        Assert.Equal("missing_inputs", missing.UnavailableReason);
        Assert.Equal("unavailable", missing.ProvenanceStatus);
        Assert.True(missing.IsSynthetic);
        Assert.False(missing.IsVerifiedSource);
        Assert.True(missing.IsReadOnlyPreview);
    }

    [Fact]
    public void EvaluateConsolidationBreakeven_SampleFavorableDefault_MatchesExactContractFixture()
    {
        var result = _evaluator.EvaluateConsolidationBreakeven();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);

        var breakeven = result.Value!;
        Assert.Equal("INR", breakeven.Currency);
        Assert.Equal("sample_favorable", breakeven.Scenario);
        Assert.Equal("14000000", breakeven.TotalPrincipalPaise);
        Assert.Equal(2400, breakeven.CurrentWeightedAprBps);
        Assert.Equal(17, breakeven.CurrentBaselineMonths);
        Assert.Equal("2963693", breakeven.CurrentTotalInterestPaise);
        Assert.Equal(1400, breakeven.ProposedAprBps);
        Assert.Equal(18, breakeven.ProposedTermMonths);
        Assert.Equal("250000", breakeven.ProcessingFeePaise);
        Assert.Equal("866813", breakeven.ProposedMonthlyInstallmentPaise);
        Assert.Equal("1602620", breakeven.ProposedTotalInterestPaise);
        Assert.Equal("1852620", breakeven.ProposedTotalCostPaise);
        Assert.Equal("1111073", breakeven.NetSavingsOrCostPaise);
        Assert.Equal("1111073", breakeven.NetSavingsPaise);
        Assert.Equal("0", breakeven.NetCostPaise);
        Assert.Equal("net_savings", breakeven.NetOutcome);
        Assert.Equal(3, breakeven.BreakevenMonths);
        Assert.True(breakeven.IsFavorable);
        Assert.False(breakeven.IsHigherAprWarning);
        Assert.True(breakeven.IsAvailable);
        Assert.Null(breakeven.UnavailableReason);
        Assert.True(breakeven.IsSynthetic);
        Assert.False(breakeven.IsVerifiedSource);
        Assert.True(breakeven.IsReadOnlyPreview);
        Assert.Equal("synthetic_preview", breakeven.ProvenanceStatus);
        Assert.Equal(PreviewConsolidationBreakevenConstants.BoundaryNotice, breakeven.BoundaryNotice);
        Assert.Equal(PreviewConsolidationBreakevenConstants.ConsolidationRecommendationNotice, breakeven.RecommendationNotice);
        Assert.Equal(PreviewConsolidationBreakevenConstants.NonAdviceNotice, breakeven.NonAdviceNotice);
    }

    [Fact]
    public void EvaluateConsolidationBreakeven_UnfavorableAprFeeHeavyAndZeroFee_MatchExactContractRules()
    {
        var unfavorableApr = _evaluator.EvaluateConsolidationBreakeven(scenario: "sample_unfavorable_apr").Value!;
        Assert.Equal(2400, unfavorableApr.CurrentWeightedAprBps);
        Assert.Equal(2800, unfavorableApr.ProposedAprBps);
        Assert.Equal("961420", unfavorableApr.ProposedMonthlyInstallmentPaise);
        Assert.Equal("3305560", unfavorableApr.ProposedTotalInterestPaise);
        Assert.Equal("3555560", unfavorableApr.ProposedTotalCostPaise);
        Assert.Equal("591867", unfavorableApr.NetSavingsOrCostPaise);
        Assert.Equal("0", unfavorableApr.NetSavingsPaise);
        Assert.Equal("591867", unfavorableApr.NetCostPaise);
        Assert.Equal("net_cost", unfavorableApr.NetOutcome);
        Assert.Null(unfavorableApr.BreakevenMonths);
        Assert.False(unfavorableApr.IsFavorable);
        Assert.True(unfavorableApr.IsHigherAprWarning);
        Assert.True(unfavorableApr.IsAvailable);

        var feeHeavy = _evaluator.EvaluateConsolidationBreakeven(scenario: "sample_fee_heavy").Value!;
        Assert.Equal("1602620", feeHeavy.ProposedTotalInterestPaise);
        Assert.Equal("3402620", feeHeavy.ProposedTotalCostPaise);
        Assert.Equal("438927", feeHeavy.NetSavingsOrCostPaise);
        Assert.Equal("0", feeHeavy.NetSavingsPaise);
        Assert.Equal("438927", feeHeavy.NetCostPaise);
        Assert.Equal("net_cost", feeHeavy.NetOutcome);
        Assert.Null(feeHeavy.BreakevenMonths);
        Assert.False(feeHeavy.IsFavorable);
        Assert.False(feeHeavy.IsHigherAprWarning);
        Assert.True(feeHeavy.IsAvailable);

        var zeroFee = _evaluator.EvaluateConsolidationBreakeven(scenario: "zero_fee").Value!;
        Assert.Equal("0", zeroFee.ProcessingFeePaise);
        Assert.Equal("1602620", zeroFee.ProposedTotalCostPaise);
        Assert.Equal("1361073", zeroFee.NetSavingsOrCostPaise);
        Assert.Equal("1361073", zeroFee.NetSavingsPaise);
        Assert.Equal("0", zeroFee.NetCostPaise);
        Assert.Equal("net_savings", zeroFee.NetOutcome);
        Assert.Equal(1, zeroFee.BreakevenMonths);
        Assert.True(zeroFee.IsFavorable);
        Assert.False(zeroFee.IsHigherAprWarning);
        Assert.True(zeroFee.IsAvailable);
    }

    [Fact]
    public void EvaluateConsolidationBreakeven_ExactBreakEvenAndHigherAprShortTermGuard_HoldInvariants()
    {
        // Exact break_even: processingFeePaise == currentTotalInterestPaise - proposedTotalInterestPaise (2963693 - 1602620 = 1361073)
        var exactBreakEven = _evaluator.EvaluateConsolidationBreakeven(
            scenario: "sample_favorable",
            proposedAprBps: 1400,
            proposedTermMonths: 18,
            processingFeePaise: "1361073").Value!;

        Assert.Equal("2963693", exactBreakEven.ProposedTotalCostPaise);
        Assert.Equal("0", exactBreakEven.NetSavingsOrCostPaise);
        Assert.Equal("0", exactBreakEven.NetSavingsPaise);
        Assert.Equal("0", exactBreakEven.NetCostPaise);
        Assert.Equal("break_even", exactBreakEven.NetOutcome);
        Assert.Null(exactBreakEven.BreakevenMonths);
        Assert.False(exactBreakEven.IsFavorable);
        Assert.False(exactBreakEven.IsHigherAprWarning);

        // Higher APR (2500 > 2400) with short term (6 months) still yields net_savings,
        // yet isHigherAprWarning forces isFavorable = false and breakevenMonths = null.
        var higherAprShortTerm = _evaluator.EvaluateConsolidationBreakeven(
            scenario: "sample_favorable",
            proposedAprBps: 2500,
            proposedTermMonths: 6,
            processingFeePaise: "0").Value!;

        Assert.Equal("net_savings", higherAprShortTerm.NetOutcome);
        Assert.True(higherAprShortTerm.IsHigherAprWarning);
        Assert.False(higherAprShortTerm.IsFavorable);
        Assert.Null(higherAprShortTerm.BreakevenMonths);
    }

    [Fact]
    public void EvaluateConsolidationBreakeven_BoundaryAprAndTermExtremes_AreExactAndBounded()
    {
        // Min APR = 0 bps, Min Term = 1 month
        var zeroAprOneMonth = _evaluator.EvaluateConsolidationBreakeven(
            scenario: "zero_fee",
            proposedAprBps: 0,
            proposedTermMonths: 1,
            processingFeePaise: "0").Value!;
        Assert.Equal("14000000", zeroAprOneMonth.ProposedMonthlyInstallmentPaise);
        Assert.Equal("0", zeroAprOneMonth.ProposedTotalInterestPaise);
        Assert.Equal("0", zeroAprOneMonth.ProposedTotalCostPaise);
        Assert.Equal("net_savings", zeroAprOneMonth.NetOutcome);
        Assert.Equal(1, zeroAprOneMonth.BreakevenMonths);
        Assert.True(zeroAprOneMonth.IsFavorable);

        // Max APR = 10000 bps (100%), Max Term = 360 months
        var maxAprMaxTerm = _evaluator.EvaluateConsolidationBreakeven(
            scenario: "sample_unfavorable_apr",
            proposedAprBps: 10000,
            proposedTermMonths: 360,
            processingFeePaise: "0").Value!;
        Assert.True(maxAprMaxTerm.IsAvailable);
        Assert.True(maxAprMaxTerm.IsHigherAprWarning);
        Assert.False(maxAprMaxTerm.IsFavorable);
        Assert.Equal("net_cost", maxAprMaxTerm.NetOutcome);
        Assert.Null(maxAprMaxTerm.BreakevenMonths);
        Assert.Matches(ComputedPaiseRegex, maxAprMaxTerm.ProposedMonthlyInstallmentPaise!);
        Assert.Matches(ComputedPaiseRegex, maxAprMaxTerm.ProposedTotalInterestPaise!);

        // Half-up weighted APR rounding and clamping check
        var syntheticSeeds = new SyntheticPayoffDebtSeed[]
        {
            new("a", "A", "Loan", "INR", "100", "10", 1000, "10%", true, false),
            new("b", "B", "Loan", "INR", "100", "10", 1001, "10.01%", true, false)
        };
        // (100*1000 + 100*1001 + 100) / 200 = 200200 / 200 = 1001
        Assert.Equal(1001, PreviewConsolidationBreakevenEvaluator.ComputeWeightedAprBpsHalfUp(syntheticSeeds));

        var clampedSeeds = new SyntheticPayoffDebtSeed[]
        {
            new("c", "C", "Loan", "INR", "100", "10", 15000, "150%", true, false)
        };
        Assert.Equal(10_000, PreviewConsolidationBreakevenEvaluator.ComputeWeightedAprBpsHalfUp(clampedSeeds));
    }

    [Fact]
    public void EvaluateConsolidationBreakeven_MissingInputs_RemainsUnavailableWithoutCoercionToZero()
    {
        var missingAll = _evaluator.EvaluateConsolidationBreakeven(scenario: "missing_inputs").Value!;
        Assert.Equal("missing_inputs", missingAll.Scenario);
        Assert.Null(missingAll.TotalPrincipalPaise);
        Assert.Null(missingAll.CurrentWeightedAprBps);
        Assert.Null(missingAll.CurrentBaselineMonths);
        Assert.Null(missingAll.CurrentTotalInterestPaise);
        Assert.Null(missingAll.ProposedAprBps);
        Assert.Null(missingAll.ProposedTermMonths);
        Assert.Null(missingAll.ProcessingFeePaise);
        Assert.Null(missingAll.ProposedMonthlyInstallmentPaise);
        Assert.Null(missingAll.ProposedTotalInterestPaise);
        Assert.Null(missingAll.ProposedTotalCostPaise);
        Assert.Null(missingAll.NetSavingsOrCostPaise);
        Assert.Null(missingAll.NetSavingsPaise);
        Assert.Null(missingAll.NetCostPaise);
        Assert.Equal("unavailable", missingAll.NetOutcome);
        Assert.Null(missingAll.BreakevenMonths);
        Assert.False(missingAll.IsFavorable);
        Assert.False(missingAll.IsHigherAprWarning);
        Assert.False(missingAll.IsAvailable);
        Assert.Equal("missing_inputs", missingAll.UnavailableReason);
        Assert.Equal("unavailable", missingAll.ProvenanceStatus);

        var partialOverride = _evaluator.EvaluateConsolidationBreakeven(
            scenario: "missing_inputs",
            proposedAprBps: 1400,
            proposedTermMonths: 18,
            processingFeePaise: null).Value!;
        Assert.Equal(1400, partialOverride.ProposedAprBps);
        Assert.Equal(18, partialOverride.ProposedTermMonths);
        Assert.Null(partialOverride.ProcessingFeePaise);
        Assert.Null(partialOverride.ProposedTotalInterestPaise);
        Assert.False(partialOverride.IsAvailable);
        Assert.Equal("unavailable", partialOverride.NetOutcome);
        Assert.Equal("missing_inputs", partialOverride.UnavailableReason);
    }

    [Theory]
    [InlineData("unknown_scenario", null, null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("", null, null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("sample_targeted", "01", null, null, null, "INVALID_PAISE_AMOUNT", "lumpSumPaise")]
    [InlineData("sample_targeted", "-100", null, null, null, "INVALID_PAISE_AMOUNT", "lumpSumPaise")]
    [InlineData("sample_targeted", "10.50", null, null, null, "INVALID_PAISE_AMOUNT", "lumpSumPaise")]
    [InlineData("sample_targeted", "1000000000000000000", null, null, null, "INVALID_PAISE_AMOUNT", "lumpSumPaise")]
    [InlineData("sample_targeted", "", null, null, null, "INVALID_PAISE_AMOUNT", "lumpSumPaise")]
    [InlineData("sample_targeted", null, "unknown-bucket", null, null, "UNKNOWN_TARGET_BUCKET", "targetBucketId")]
    [InlineData("sample_targeted", null, "acct_123", null, null, "UNKNOWN_TARGET_BUCKET", "targetBucketId")]
    [InlineData("sample_targeted", null, "", null, null, "UNKNOWN_TARGET_BUCKET", "targetBucketId")]
    [InlineData("sample_targeted", null, null, "unknown", null, "INVALID_STRATEGY", "strategy")]
    [InlineData("sample_targeted", null, null, "avalanche", "2026-02-30", "INVALID_CALENDAR_DATE", "referenceDate")]
    [InlineData("sample_targeted", null, null, "avalanche", "1899-12-31", "INVALID_CALENDAR_DATE", "referenceDate")]
    [InlineData("sample_targeted", null, null, "avalanche", "2026/11/18", "INVALID_CALENDAR_DATE", "referenceDate")]
    public void EvaluateLumpSumImpact_InvalidInputs_FailClosedWithExpectedErrorCode(
        string scenario,
        string? lumpSumPaise,
        string? targetBucketId,
        string? strategy,
        string? referenceDate,
        string expectedCode,
        string expectedField)
    {
        var result = _evaluator.EvaluateLumpSumImpact(
            scenario,
            lumpSumPaise,
            targetBucketId,
            strategy,
            referenceDate);

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(expectedCode, result.Error!.Code);
        Assert.Equal(expectedField, result.Error.Field);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(result.Error.Message));
    }

    [Theory]
    [InlineData("unknown_scenario", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("", null, null, null, "INVALID_SCENARIO", "scenario")]
    [InlineData("sample_favorable", -1, null, null, "INVALID_APR_BPS", "proposedAprBps")]
    [InlineData("sample_favorable", 10001, null, null, "INVALID_APR_BPS", "proposedAprBps")]
    [InlineData("sample_favorable", null, 0, null, "INVALID_TERM_MONTHS", "proposedTermMonths")]
    [InlineData("sample_favorable", null, -5, null, "INVALID_TERM_MONTHS", "proposedTermMonths")]
    [InlineData("sample_favorable", null, 361, null, "INVALID_TERM_MONTHS", "proposedTermMonths")]
    [InlineData("sample_favorable", null, null, "01", "INVALID_PAISE_AMOUNT", "processingFeePaise")]
    [InlineData("sample_favorable", null, null, "-1", "INVALID_PAISE_AMOUNT", "processingFeePaise")]
    [InlineData("sample_favorable", null, null, "12.34", "INVALID_PAISE_AMOUNT", "processingFeePaise")]
    [InlineData("sample_favorable", null, null, "1000000000000000000", "INVALID_PAISE_AMOUNT", "processingFeePaise")]
    [InlineData("sample_favorable", null, null, "", "INVALID_PAISE_AMOUNT", "processingFeePaise")]
    public void EvaluateConsolidationBreakeven_InvalidInputs_FailClosedWithExpectedErrorCode(
        string scenario,
        int? proposedAprBps,
        int? proposedTermMonths,
        string? processingFeePaise,
        string expectedCode,
        string expectedField)
    {
        var result = _evaluator.EvaluateConsolidationBreakeven(
            scenario,
            proposedAprBps,
            proposedTermMonths,
            processingFeePaise);

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal(expectedCode, result.Error!.Code);
        Assert.Equal(expectedField, result.Error.Field);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(result.Error.Message));
    }

    [Fact]
    public void DomainModelsAndEvaluator_ExposeZeroFloatingPointTypesAndSerializeCleanPaiseStrings()
    {
        var modelTypes = new[]
        {
            typeof(PreviewLumpSumImpactResult),
            typeof(PreviewConsolidationBreakevenResult),
            typeof(SyntheticLumpSumScenarioSeed),
            typeof(SyntheticConsolidationScenarioSeed)
        };

        foreach (var type in modelTypes)
        {
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.NotEqual(typeof(float), prop.PropertyType);
                Assert.NotEqual(typeof(double), prop.PropertyType);
                Assert.NotEqual(typeof(decimal), prop.PropertyType);
                Assert.NotEqual(typeof(float?), prop.PropertyType);
                Assert.NotEqual(typeof(double?), prop.PropertyType);
                Assert.NotEqual(typeof(decimal?), prop.PropertyType);
            }
        }

        var lumpSumJson = JsonSerializer.Serialize(_evaluator.EvaluateLumpSumImpact().Value!);
        var breakevenJson = JsonSerializer.Serialize(_evaluator.EvaluateConsolidationBreakeven().Value!);

        using var lumpSumDoc = JsonDocument.Parse(lumpSumJson);
        Assert.Equal(JsonValueKind.String, lumpSumDoc.RootElement.GetProperty("LumpSumPaise").ValueKind);
        Assert.Equal(JsonValueKind.String, lumpSumDoc.RootElement.GetProperty("InterestSavedPaise").ValueKind);

        using var breakevenDoc = JsonDocument.Parse(breakevenJson);
        Assert.Equal(JsonValueKind.String, breakevenDoc.RootElement.GetProperty("TotalPrincipalPaise").ValueKind);
        Assert.Equal(JsonValueKind.String, breakevenDoc.RootElement.GetProperty("NetSavingsOrCostPaise").ValueKind);
    }
}
