namespace DebtFree.Api.Tests;

using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using DebtFree.Api;
using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewFinancialHealthDomainTests
{
    private static readonly Regex ComputedPaiseRegex = new("^(0|[1-9][0-9]{0,19})$", RegexOptions.Compiled);

    private readonly PreviewFinancialHealthRead _reader = new();

    [Fact]
    public void ImmutableDefaultValues_SeedsAndConstants_MatchContract()
    {
        Assert.Equal("INR", PreviewFinancialHealthConstants.DefaultCurrency);
        Assert.Equal("Not bank-verified", PreviewFinancialHealthConstants.VerificationStatus);
        Assert.Equal("synthetic_preview", PreviewFinancialHealthConstants.ProvenanceStatusSyntheticPreview);
        Assert.Equal("unavailable", PreviewFinancialHealthConstants.ProvenanceStatusUnavailable);

        Assert.Equal("sample_moderate", PreviewFinancialHealthConstants.DefaultDtiScenario);
        Assert.Equal(3600, PreviewFinancialHealthConstants.HealthyMaxExclusiveBps);
        Assert.Equal(3600, PreviewFinancialHealthConstants.ModerateMinInclusiveBps);
        Assert.Equal(4300, PreviewFinancialHealthConstants.ModerateMaxInclusiveBps);
        Assert.Equal(4300, PreviewFinancialHealthConstants.StrainedMinExclusiveBps);
        Assert.Equal(1_000_000, PreviewFinancialHealthConstants.MaxBasisPoints);

        Assert.Equal("sample_shortfall", PreviewFinancialHealthConstants.DefaultBufferScenario);
        Assert.Equal(1, PreviewFinancialHealthConstants.MinTargetMonths);
        Assert.Equal(12, PreviewFinancialHealthConstants.MaxTargetMonths);
        Assert.Equal(3, PreviewFinancialHealthConstants.DefaultTargetMonths);
        Assert.Equal(12_000, PreviewFinancialHealthConstants.MaxCoverageMonthsTenths);

        Assert.Equal(
            [
                "sample_healthy",
                "sample_moderate",
                "sample_strained",
                "zero_obligations",
                "zero_income",
                "missing_inputs"
            ],
            PreviewFinancialHealthConstants.AllowedDtiScenarios);
        Assert.Equal(["unavailable", "healthy", "moderate", "strained"], PreviewFinancialHealthConstants.AllowedDtiBands);
        Assert.Equal(
            [
                "sample_shortfall",
                "sample_on_target",
                "sample_surplus",
                "zero_reserve",
                "zero_essentials",
                "missing_inputs"
            ],
            PreviewFinancialHealthConstants.AllowedBufferScenarios);
        Assert.Equal(["unavailable", "shortfall", "on_target", "surplus"], PreviewFinancialHealthConstants.AllowedBufferStatuses);
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], PreviewFinancialHealthConstants.PreservedDeliveryGates);

        Assert.Equal(6, PreviewFinancialHealthRead.DefaultDtiSeeds.Count);
        Assert.Equal(6, PreviewFinancialHealthRead.DefaultEmergencyBufferSeeds.Count);

        foreach (var seed in PreviewFinancialHealthRead.DefaultDtiSeeds.Values)
        {
            Assert.True(seed.IsSynthetic);
            Assert.False(seed.IsVerifiedSource);
        }

        foreach (var seed in PreviewFinancialHealthRead.DefaultEmergencyBufferSeeds.Values)
        {
            Assert.True(seed.IsSynthetic);
            Assert.False(seed.IsVerifiedSource);
        }

        // Exposed collections must reject mutation attempts.
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewFinancialHealthConstants.AllowedDtiScenarios)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewFinancialHealthConstants.AllowedDtiBands)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewFinancialHealthConstants.AllowedBufferScenarios)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewFinancialHealthConstants.AllowedBufferStatuses)[0] = "mutated");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewFinancialHealthConstants.PreservedDeliveryGates)[0] = "APPROVED");
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, SyntheticDtiScenarioSeed>)PreviewFinancialHealthRead.DefaultDtiSeeds).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, SyntheticEmergencyBufferScenarioSeed>)PreviewFinancialHealthRead.DefaultEmergencyBufferSeeds).Clear());
    }

    [Fact]
    public void PreviewDtiReadiness_DefaultModerateExample_MatchesExactContractResponse()
    {
        var result = _reader.GetPreviewDtiReadiness();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);

        var dti = result.Value!;
        Assert.Equal("INR", dti.Currency);
        Assert.Equal("sample_moderate", dti.Scenario);
        Assert.Equal("10000000", dti.MonthlyIncomePaise);
        Assert.Equal("4000000", dti.MonthlyObligationsPaise);
        Assert.Equal(4000, dti.DtiBasisPoints);
        Assert.Equal("moderate", dti.Band);
        Assert.Equal("Moderate (36.00% - 43.00%)", dti.BandLabel);
        Assert.True(dti.IsAvailable);
        Assert.Null(dti.UnavailableReason);
        Assert.Equal(3600, dti.HealthyThresholdBps);
        Assert.Equal(4300, dti.ModerateUpperThresholdBps);
        Assert.True(dti.IsSynthetic);
        Assert.False(dti.IsVerifiedSource);
        Assert.True(dti.IsReadOnlyPreview);
        Assert.Equal("synthetic_preview", dti.ProvenanceStatus);
        Assert.Equal(PreviewFinancialHealthConstants.BoundaryNotice, dti.BoundaryNotice);
        Assert.Equal(PreviewFinancialHealthConstants.DtiRecommendationNotice, dti.RecommendationNotice);
    }

    [Theory]
    [InlineData("10000000", "3599000", 3599, "healthy", "Healthy (< 36.00%)")]
    [InlineData("10000000", "3600000", 3600, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("10000000", "4300000", 4300, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("10000000", "4301000", 4301, "strained", "Strained (> 43.00%)")]
    [InlineData("100000", "35994", 3599, "healthy", "Healthy (< 36.00%)")]
    [InlineData("100000", "35995", 3600, "moderate", "Moderate (36.00% - 43.00%)")]
    [InlineData("100000", "43005", 4301, "strained", "Strained (> 43.00%)")]
    public void PreviewDtiReadiness_BandBoundariesAndHalfUpRounding_MatchExactThresholds(
        string incomePaise,
        string obligationsPaise,
        int expectedBps,
        string expectedBand,
        string expectedLabel)
    {
        var result = _reader.GetPreviewDtiReadiness(
            scenario: "sample_moderate",
            monthlyIncomePaise: incomePaise,
            monthlyObligationsPaise: obligationsPaise);

        Assert.True(result.IsValid);
        var dti = result.Value!;
        Assert.Equal(expectedBps, dti.DtiBasisPoints);
        Assert.Equal(expectedBand, dti.Band);
        Assert.Equal(expectedLabel, dti.BandLabel);
        Assert.True(dti.IsAvailable);
        Assert.Null(dti.UnavailableReason);
        Assert.Equal("synthetic_preview", dti.ProvenanceStatus);
    }

    [Fact]
    public void PreviewDtiReadiness_ZeroVsMissingAndExtremeBigInteger_PreserveTruthfulState()
    {
        var zeroObligations = _reader.GetPreviewDtiReadiness(scenario: "zero_obligations").Value!;
        Assert.Equal("10000000", zeroObligations.MonthlyIncomePaise);
        Assert.Equal("0", zeroObligations.MonthlyObligationsPaise);
        Assert.Equal(0, zeroObligations.DtiBasisPoints);
        Assert.Equal("healthy", zeroObligations.Band);
        Assert.Equal("Healthy (< 36.00%)", zeroObligations.BandLabel);
        Assert.True(zeroObligations.IsAvailable);
        Assert.Null(zeroObligations.UnavailableReason);
        Assert.Equal("synthetic_preview", zeroObligations.ProvenanceStatus);

        var zeroIncome = _reader.GetPreviewDtiReadiness(scenario: "zero_income").Value!;
        Assert.Equal("0", zeroIncome.MonthlyIncomePaise);
        Assert.Equal("2500000", zeroIncome.MonthlyObligationsPaise);
        Assert.Null(zeroIncome.DtiBasisPoints);
        Assert.Equal("unavailable", zeroIncome.Band);
        Assert.Equal("Unavailable", zeroIncome.BandLabel);
        Assert.False(zeroIncome.IsAvailable);
        Assert.Equal("zero_income", zeroIncome.UnavailableReason);
        Assert.Equal("unavailable", zeroIncome.ProvenanceStatus);

        var missingInputs = _reader.GetPreviewDtiReadiness(scenario: "missing_inputs").Value!;
        Assert.Null(missingInputs.MonthlyIncomePaise);
        Assert.Null(missingInputs.MonthlyObligationsPaise);
        Assert.Null(missingInputs.DtiBasisPoints);
        Assert.Equal("unavailable", missingInputs.Band);
        Assert.Equal("Unavailable", missingInputs.BandLabel);
        Assert.False(missingInputs.IsAvailable);
        Assert.Equal("missing_inputs", missingInputs.UnavailableReason);
        Assert.Equal("unavailable", missingInputs.ProvenanceStatus);

        // Partial override over missing_inputs must still remain unavailable and never coerce null to 0.
        var onlyIncome = _reader.GetPreviewDtiReadiness(
            scenario: "missing_inputs",
            monthlyIncomePaise: "5000000").Value!;
        Assert.Equal("5000000", onlyIncome.MonthlyIncomePaise);
        Assert.Null(onlyIncome.MonthlyObligationsPaise);
        Assert.Null(onlyIncome.DtiBasisPoints);
        Assert.Equal("unavailable", onlyIncome.Band);
        Assert.False(onlyIncome.IsAvailable);
        Assert.Equal("missing_inputs", onlyIncome.UnavailableReason);
        Assert.Equal("unavailable", onlyIncome.ProvenanceStatus);

        // Extreme max-18-digit ratio clamps safely at 1,000,000 bps without Int32 overflow.
        var clamped = _reader.GetPreviewDtiReadiness(
            scenario: "sample_strained",
            monthlyIncomePaise: "1",
            monthlyObligationsPaise: PreviewContractConstants.MaxValuePaise).Value!;
        Assert.Equal(1_000_000, clamped.DtiBasisPoints);
        Assert.Equal("strained", clamped.Band);
        Assert.True(clamped.IsAvailable);
    }

    [Fact]
    public void PreviewEmergencyBuffer_DefaultShortfallExample_MatchesExactContractResponse()
    {
        var result = _reader.GetPreviewEmergencyBuffer();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);

        var buffer = result.Value!;
        Assert.Equal("INR", buffer.Currency);
        Assert.Equal("sample_shortfall", buffer.Scenario);
        Assert.Equal(3, buffer.TargetMonths);
        Assert.Equal("4500000", buffer.LiquidReservePaise);
        Assert.Equal("3000000", buffer.MonthlyEssentialPaise);
        Assert.Equal("9000000", buffer.TargetBufferPaise);
        Assert.Equal("4500000", buffer.ShortfallOrSurplusPaise);
        Assert.Equal("4500000", buffer.ShortfallPaise);
        Assert.Equal("0", buffer.SurplusPaise);
        Assert.Equal(15, buffer.CoverageMonthsTenths);
        Assert.Equal("shortfall", buffer.BufferStatus);
        Assert.Equal("Shortfall below target", buffer.StatusLabel);
        Assert.True(buffer.IsAvailable);
        Assert.Null(buffer.UnavailableReason);
        Assert.True(buffer.IsSynthetic);
        Assert.False(buffer.IsVerifiedSource);
        Assert.True(buffer.IsReadOnlyPreview);
        Assert.Equal("synthetic_preview", buffer.ProvenanceStatus);
        Assert.Equal(PreviewFinancialHealthConstants.BoundaryNotice, buffer.BoundaryNotice);
        Assert.Equal(PreviewFinancialHealthConstants.BufferRecommendationNotice, buffer.RecommendationNotice);
    }

    [Fact]
    public void PreviewEmergencyBuffer_OnTargetSurplusZeroAndMissingStates_CalculateTruthfully()
    {
        var onTarget = _reader.GetPreviewEmergencyBuffer(scenario: "sample_on_target").Value!;
        Assert.Equal("9000000", onTarget.TargetBufferPaise);
        Assert.Equal("0", onTarget.ShortfallOrSurplusPaise);
        Assert.Equal("0", onTarget.ShortfallPaise);
        Assert.Equal("0", onTarget.SurplusPaise);
        Assert.Equal(30, onTarget.CoverageMonthsTenths);
        Assert.Equal("on_target", onTarget.BufferStatus);
        Assert.Equal("On target", onTarget.StatusLabel);
        Assert.True(onTarget.IsAvailable);

        var surplus = _reader.GetPreviewEmergencyBuffer(scenario: "sample_surplus").Value!;
        Assert.Equal("9000000", surplus.TargetBufferPaise);
        Assert.Equal("6000000", surplus.ShortfallOrSurplusPaise);
        Assert.Equal("0", surplus.ShortfallPaise);
        Assert.Equal("6000000", surplus.SurplusPaise);
        Assert.Equal(50, surplus.CoverageMonthsTenths);
        Assert.Equal("surplus", surplus.BufferStatus);
        Assert.Equal("Surplus above target", surplus.StatusLabel);
        Assert.True(surplus.IsAvailable);

        var zeroReserve = _reader.GetPreviewEmergencyBuffer(scenario: "zero_reserve").Value!;
        Assert.Equal("0", zeroReserve.LiquidReservePaise);
        Assert.Equal("9000000", zeroReserve.TargetBufferPaise);
        Assert.Equal("9000000", zeroReserve.ShortfallOrSurplusPaise);
        Assert.Equal("9000000", zeroReserve.ShortfallPaise);
        Assert.Equal("0", zeroReserve.SurplusPaise);
        Assert.Equal(0, zeroReserve.CoverageMonthsTenths);
        Assert.Equal("shortfall", zeroReserve.BufferStatus);
        Assert.True(zeroReserve.IsAvailable);
        Assert.Equal("synthetic_preview", zeroReserve.ProvenanceStatus);

        var zeroEssentials = _reader.GetPreviewEmergencyBuffer(scenario: "zero_essentials").Value!;
        Assert.Equal("4500000", zeroEssentials.LiquidReservePaise);
        Assert.Equal("0", zeroEssentials.MonthlyEssentialPaise);
        Assert.Null(zeroEssentials.TargetBufferPaise);
        Assert.Null(zeroEssentials.ShortfallOrSurplusPaise);
        Assert.Null(zeroEssentials.ShortfallPaise);
        Assert.Null(zeroEssentials.SurplusPaise);
        Assert.Null(zeroEssentials.CoverageMonthsTenths);
        Assert.Equal("unavailable", zeroEssentials.BufferStatus);
        Assert.Equal("Unavailable", zeroEssentials.StatusLabel);
        Assert.False(zeroEssentials.IsAvailable);
        Assert.Equal("zero_essential_expenses", zeroEssentials.UnavailableReason);
        Assert.Equal("unavailable", zeroEssentials.ProvenanceStatus);

        var missing = _reader.GetPreviewEmergencyBuffer(scenario: "missing_inputs").Value!;
        Assert.Null(missing.LiquidReservePaise);
        Assert.Null(missing.MonthlyEssentialPaise);
        Assert.Null(missing.TargetBufferPaise);
        Assert.Null(missing.ShortfallOrSurplusPaise);
        Assert.Null(missing.ShortfallPaise);
        Assert.Null(missing.SurplusPaise);
        Assert.Null(missing.CoverageMonthsTenths);
        Assert.Equal("unavailable", missing.BufferStatus);
        Assert.False(missing.IsAvailable);
        Assert.Equal("missing_inputs", missing.UnavailableReason);
        Assert.Equal("unavailable", missing.ProvenanceStatus);

        // Max 18-digit paise essentials * 12 months yields exact 20-digit BigInteger without precision loss.
        var maxHorizon = _reader.GetPreviewEmergencyBuffer(
            scenario: "sample_shortfall",
            liquidReservePaise: "0",
            monthlyEssentialPaise: PreviewContractConstants.MaxValuePaise,
            targetMonths: 12).Value!;
        var expectedMaxTarget = (BigInteger.Parse(PreviewContractConstants.MaxValuePaise, CultureInfo.InvariantCulture) * 12)
            .ToString(CultureInfo.InvariantCulture);
        Assert.Equal(expectedMaxTarget, maxHorizon.TargetBufferPaise);
        Assert.Equal(expectedMaxTarget, maxHorizon.ShortfallPaise);
        Assert.Equal(expectedMaxTarget, maxHorizon.ShortfallOrSurplusPaise);
        Assert.Equal("0", maxHorizon.SurplusPaise);
        Assert.Matches(ComputedPaiseRegex, maxHorizon.TargetBufferPaise!);

        // Extreme reserve-to-essentials ratio clamps safely at 12000 tenths.
        var clampedCoverage = _reader.GetPreviewEmergencyBuffer(
            scenario: "sample_surplus",
            liquidReservePaise: PreviewContractConstants.MaxValuePaise,
            monthlyEssentialPaise: "1",
            targetMonths: 1).Value!;
        Assert.Equal(12_000, clampedCoverage.CoverageMonthsTenths);
        Assert.Equal("surplus", clampedCoverage.BufferStatus);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("SAMPLE_MODERATE")]
    [InlineData("unknown")]
    [InlineData("bearer jwt_token")]
    [InlineData("hdfc")]
    public void MalformedScenario_ReturnsDeterministicErrorCode(string badScenario)
    {
        var dtiResult = _reader.GetPreviewDtiReadiness(scenario: badScenario);
        Assert.False(dtiResult.IsValid);
        Assert.Equal("INVALID_SCENARIO", dtiResult.Error!.Code);
        Assert.Equal("scenario", dtiResult.Error.Field);
        Assert.Equal("Scenario is not a supported preview scenario.", dtiResult.Error.Message);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(dtiResult.Error.Message));

        var bufferResult = _reader.GetPreviewEmergencyBuffer(scenario: badScenario);
        Assert.False(bufferResult.IsValid);
        Assert.Equal("INVALID_SCENARIO", bufferResult.Error!.Code);
        Assert.Equal("scenario", bufferResult.Error.Field);
        Assert.Equal("Scenario is not a supported preview scenario.", bufferResult.Error.Message);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(bufferResult.Error.Message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-1")]
    [InlineData("01")]
    [InlineData("10.50")]
    [InlineData("1,000")]
    [InlineData("abc")]
    [InlineData("1000000000000000000")]
    [InlineData("password=secret")]
    public void MalformedPaiseInputs_ReturnDeterministicErrorCode(string badPaise)
    {
        var badIncome = _reader.GetPreviewDtiReadiness(monthlyIncomePaise: badPaise);
        Assert.False(badIncome.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", badIncome.Error!.Code);
        Assert.Equal("monthlyIncomePaise", badIncome.Error.Field);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(badIncome.Error.Message));

        var badObligations = _reader.GetPreviewDtiReadiness(monthlyObligationsPaise: badPaise);
        Assert.False(badObligations.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", badObligations.Error!.Code);
        Assert.Equal("monthlyObligationsPaise", badObligations.Error.Field);

        var badReserve = _reader.GetPreviewEmergencyBuffer(liquidReservePaise: badPaise);
        Assert.False(badReserve.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", badReserve.Error!.Code);
        Assert.Equal("liquidReservePaise", badReserve.Error.Field);

        var badEssentials = _reader.GetPreviewEmergencyBuffer(monthlyEssentialPaise: badPaise);
        Assert.False(badEssentials.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", badEssentials.Error!.Code);
        Assert.Equal("monthlyEssentialPaise", badEssentials.Error.Field);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(13)]
    [InlineData(99)]
    public void OutOfBoundsTargetMonths_ReturnsDeterministicErrorCode(int badTargetMonths)
    {
        var result = _reader.GetPreviewEmergencyBuffer(targetMonths: badTargetMonths);
        Assert.False(result.IsValid);
        Assert.Equal("INVALID_TARGET_MONTHS", result.Error!.Code);
        Assert.Equal("targetMonths", result.Error.Field);
        Assert.Equal("Target months must be an integer between 1 and 12.", result.Error.Message);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(result.Error.Message));
    }

    [Fact]
    public void ZeroFloatingPointTypesZeroTokensAndZeroGraphQLRegistration_Enforced()
    {
        var provenance = PreviewFinancialHealthRead.DefaultProvenance;
        Assert.True(provenance.IsSynthetic);
        Assert.False(provenance.IsVerifiedSource);
        Assert.Equal("synthetic_preview", provenance.ProvenanceStatus);
        Assert.True(provenance.IsReadOnlyPreview);

        var sessionPolicy = PreviewFinancialHealthRead.DefaultSessionSecurity;
        Assert.True(sessionPolicy.Enforced);
        Assert.Null(sessionPolicy.Session);
        Assert.Null(sessionPolicy.Token);
        Assert.False(sessionPolicy.AllowBearerTokens);
        Assert.False(sessionPolicy.AllowSessionCookies);
        Assert.False(sessionPolicy.AllowJwtTokens);

        var mutationPolicy = PreviewFinancialHealthRead.DefaultMutationSecurity;
        Assert.True(mutationPolicy.Enforced);
        Assert.False(mutationPolicy.MutationsAllowed);
        Assert.False(mutationPolicy.SubscriptionsAllowed);
        Assert.False(mutationPolicy.AllowWriteTokens);
        Assert.False(mutationPolicy.CsrfSessionElevation);

        var dti = _reader.GetPreviewDtiReadiness().Value!;
        var buffer = _reader.GetPreviewEmergencyBuffer().Value!;
        var payloads = new[]
        {
            JsonSerializer.Serialize(PreviewFinancialHealthRead.DefaultDtiSeeds),
            JsonSerializer.Serialize(PreviewFinancialHealthRead.DefaultEmergencyBufferSeeds),
            JsonSerializer.Serialize(dti),
            JsonSerializer.Serialize(buffer),
            JsonSerializer.Serialize(provenance)
        };

        foreach (var json in payloads)
        {
            foreach (var brand in PreviewContractConstants.ForbiddenBankBrands)
            {
                Assert.DoesNotContain(brand, json, StringComparison.OrdinalIgnoreCase);
            }

            foreach (var cred in PreviewContractConstants.ForbiddenCredentialTokens)
            {
                Assert.DoesNotContain(cred, json, StringComparison.OrdinalIgnoreCase);
            }
        }

        // Verify domain models have zero floating-point properties and zero token/credential members.
        string[] forbiddenMemberWords = ["token", "session", "password", "secret", "cookie", "jwt", "bearer"];
        Type[] domainTypes =
        [
            typeof(SyntheticDtiScenarioSeed),
            typeof(SyntheticEmergencyBufferScenarioSeed),
            typeof(PreviewDtiReadinessResult),
            typeof(PreviewEmergencyBufferResult)
        ];

        foreach (var type in domainTypes)
        {
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.NotEqual(typeof(float), prop.PropertyType);
                Assert.NotEqual(typeof(double), prop.PropertyType);
                Assert.NotEqual(typeof(float?), prop.PropertyType);
                Assert.NotEqual(typeof(double?), prop.PropertyType);

                foreach (var word in forbiddenMemberWords)
                {
                    Assert.DoesNotContain(word, prop.Name, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        // PreviewDtiReadiness (DF-BE-044) and PreviewEmergencyBuffer (DF-BE-045) are both registered on Query.
        var queryMethods = typeof(Query).GetMethods().Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("PreviewDtiReadiness", queryMethods);
        Assert.Contains("PreviewEmergencyBuffer", queryMethods);
    }
}
