namespace DebtFree.Api.Tests;

using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.RegularExpressions;
using DebtFree.Api;
using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewPayoffStrategyDomainTests
{
    private static readonly Regex PaiseRegex = new(PreviewContractConstants.PaisePattern, RegexOptions.Compiled);

    private readonly PreviewPayoffStrategyRead _reader = new();

    [Fact]
    public void ImmutableDefaultValues_FixtureDebtsAndConstants_MatchContract()
    {
        Assert.Equal("INR", PreviewPayoffStrategyConstants.DefaultCurrency);
        Assert.Equal("2026-11-18", PreviewPayoffStrategyConstants.DefaultReferenceDate);
        Assert.Equal("0", PreviewPayoffStrategyConstants.DefaultExtraMonthlyPaymentPaise);
        Assert.Equal("snowball", PreviewPayoffStrategyConstants.DefaultScheduleStrategy);
        Assert.Equal("avalanche", PreviewPayoffStrategyConstants.DefaultSavingsStrategy);
        Assert.Equal(5, PreviewPayoffStrategyConstants.InstallmentDueDayOfMonth);
        Assert.Equal(1, PreviewPayoffStrategyConstants.MinLimit);
        Assert.Equal(120, PreviewPayoffStrategyConstants.MaxLimit);
        Assert.Equal(24, PreviewPayoffStrategyConstants.DefaultLimit);
        Assert.Equal(0, PreviewPayoffStrategyConstants.MinOffset);
        Assert.Equal(1000, PreviewPayoffStrategyConstants.MaxOffset);
        Assert.Equal(0, PreviewPayoffStrategyConstants.DefaultOffset);
        Assert.Equal(600, PreviewPayoffStrategyConstants.MaxMonths);
        Assert.Equal("14000000", PreviewPayoffStrategyConstants.InitialTotalPrincipalPaise);
        Assert.Equal("1000000", PreviewPayoffStrategyConstants.BaseMonthlyBudgetPaise);
        Assert.Equal("synthetic_preview", PreviewPayoffStrategyConstants.ProvenanceStatus);
        Assert.Equal(["snowball", "avalanche"], PreviewPayoffStrategyConstants.AllowedStrategies);
        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], PreviewPayoffStrategyConstants.PreservedDeliveryGates);

        var debts = PreviewPayoffStrategyRead.DefaultFixtureDebts;
        Assert.Equal(3, debts.Count);

        Assert.Equal("fixture-personal-micro", debts[0].Id);
        Assert.Equal("3000000", debts[0].BalancePaise);
        Assert.Equal("200000", debts[0].MinimumDuePaise);
        Assert.Equal(1000, debts[0].AnnualRateBasisPoints);
        Assert.True(debts[0].IsSynthetic);
        Assert.False(debts[0].IsVerifiedSource);

        Assert.Equal("fixture-credit-card", debts[1].Id);
        Assert.Equal("5000000", debts[1].BalancePaise);
        Assert.Equal("300000", debts[1].MinimumDuePaise);
        Assert.Equal(4200, debts[1].AnnualRateBasisPoints);
        Assert.True(debts[1].IsSynthetic);
        Assert.False(debts[1].IsVerifiedSource);

        Assert.Equal("fixture-consumer-line", debts[2].Id);
        Assert.Equal("6000000", debts[2].BalancePaise);
        Assert.Equal("500000", debts[2].MinimumDuePaise);
        Assert.Equal(1600, debts[2].AnnualRateBasisPoints);
        Assert.True(debts[2].IsSynthetic);
        Assert.False(debts[2].IsVerifiedSource);

        // Exposed collections must reject mutation attempts.
        Assert.Throws<NotSupportedException>(() => ((IList<SyntheticPayoffDebtSeed>)debts).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewPayoffStrategyConstants.AllowedStrategies)[0] = "invalid");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)PreviewPayoffStrategyConstants.PreservedDeliveryGates)[0] = "APPROVED");

        var schedule = _reader.GetPreviewPaymentSchedule().Value!;
        Assert.Throws<NotSupportedException>(() => ((IList<PaymentScheduleInstallment>)schedule.Installments).Clear());
    }

    [Fact]
    public void PreviewPaymentSchedule_SnowballDefault_MatchesExactContractExampleAndInvariants()
    {
        var pageResult = _reader.GetPreviewPaymentSchedule(
            strategy: "snowball",
            extraMonthlyPaymentPaise: "0",
            limit: 3,
            offset: 0,
            referenceDate: "2026-11-18");

        Assert.True(pageResult.IsValid);
        Assert.Null(pageResult.Error);
        var page = pageResult.Value!;

        Assert.Equal("INR", page.Currency);
        Assert.Equal("snowball", page.Strategy);
        Assert.Equal("0", page.ExtraMonthlyPaymentPaise);
        Assert.Equal("2026-11-18", page.ReferenceDate);
        Assert.Equal(3, page.InstallmentCount);
        Assert.Equal(17, page.TotalCount);
        Assert.Equal(3, page.Limit);
        Assert.Equal(0, page.Offset);
        Assert.True(page.HasMore);
        Assert.Equal("14000000", page.TotalPrincipalPaise);
        Assert.Equal("2981930", page.TotalInterestPaise);
        Assert.Equal("16981930", page.TotalPaidPaise);
        Assert.Equal("2028-04-05", page.DebtFreeDate);
        Assert.True(page.IsSynthetic);
        Assert.False(page.IsVerifiedSource);
        Assert.True(page.IsReadOnlyPreview);
        Assert.Equal("synthetic_preview", page.ProvenanceStatus);
        Assert.Equal(PreviewPayoffStrategyConstants.BoundaryNotice, page.BoundaryNotice);
        Assert.Equal(PreviewPayoffStrategyConstants.RecommendationNotice, page.RecommendationNotice);

        Assert.Equal(3, page.Installments.Count);
        Assert.Equal(new PaymentScheduleInstallment(1, "2026-12-05", "720000", "280000", "1000000", "13280000"), page.Installments[0]);
        Assert.Equal(new PaymentScheduleInstallment(2, "2027-01-05", "731433", "268567", "1000000", "12548567"), page.Installments[1]);
        Assert.Equal(new PaymentScheduleInstallment(3, "2027-02-05", "743107", "256893", "1000000", "11805460"), page.Installments[2]);

        // Verify conservation invariants over full unpaginated schedule.
        var fullResult = _reader.GetPreviewPaymentSchedule(strategy: "snowball", limit: 120, offset: 0);
        Assert.True(fullResult.IsValid);
        var full = fullResult.Value!;
        Assert.False(full.HasMore);
        Assert.Equal(17, full.InstallmentCount);
        Assert.Equal(17, full.TotalCount);

        VerifyScheduleConservation(full);
    }

    [Fact]
    public void PreviewPaymentSchedule_PaginationOffsetAndLimit_PreservesTotals()
    {
        var tailResult = _reader.GetPreviewPaymentSchedule(limit: 5, offset: 15);
        Assert.True(tailResult.IsValid);
        var tail = tailResult.Value!;
        Assert.Equal(2, tail.InstallmentCount);
        Assert.Equal(17, tail.TotalCount);
        Assert.False(tail.HasMore);
        Assert.Equal(16, tail.Installments[0].InstallmentNumber);
        Assert.Equal(17, tail.Installments[1].InstallmentNumber);
        Assert.Equal("0", tail.Installments[1].RemainingBalancePaise);
        Assert.Equal("14000000", tail.TotalPrincipalPaise);
        Assert.Equal("2981930", tail.TotalInterestPaise);

        var beyondEndResult = _reader.GetPreviewPaymentSchedule(limit: 10, offset: 50);
        Assert.True(beyondEndResult.IsValid);
        var beyondEnd = beyondEndResult.Value!;
        Assert.Empty(beyondEnd.Installments);
        Assert.Equal(0, beyondEnd.InstallmentCount);
        Assert.Equal(17, beyondEnd.TotalCount);
        Assert.False(beyondEnd.HasMore);
        Assert.Equal("14000000", beyondEnd.TotalPrincipalPaise);
    }

    [Fact]
    public void PreviewPayoffStrategies_Comparison_MatchesExactContractExample()
    {
        var result = _reader.GetPreviewPayoffStrategies();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        var comparison = result.Value!;

        Assert.Equal("INR", comparison.Currency);
        Assert.Equal("2026-11-18", comparison.ReferenceDate);
        Assert.Equal("0", comparison.ExtraMonthlyPaymentPaise);
        Assert.Equal("18237", comparison.InterestDifferencePaise);
        Assert.Equal(0, comparison.MonthsDifference);
        Assert.True(comparison.IsSynthetic);
        Assert.False(comparison.IsVerifiedSource);
        Assert.True(comparison.IsReadOnlyPreview);
        Assert.Equal("synthetic_preview", comparison.ProvenanceStatus);

        Assert.Equal("snowball", comparison.Snowball.Strategy);
        Assert.Equal("lowest_balance_first", comparison.Snowball.OrderingRule);
        Assert.Equal(17, comparison.Snowball.PayoffMonths);
        Assert.Equal("2981930", comparison.Snowball.TotalInterestPaise);
        Assert.Equal("14000000", comparison.Snowball.TotalPrincipalPaise);
        Assert.Equal("16981930", comparison.Snowball.TotalPaidPaise);
        Assert.Equal("2028-04-05", comparison.Snowball.DebtFreeDate);

        Assert.Equal("avalanche", comparison.Avalanche.Strategy);
        Assert.Equal("highest_apr_first", comparison.Avalanche.OrderingRule);
        Assert.Equal(17, comparison.Avalanche.PayoffMonths);
        Assert.Equal("2963693", comparison.Avalanche.TotalInterestPaise);
        Assert.Equal("14000000", comparison.Avalanche.TotalPrincipalPaise);
        Assert.Equal("16963693", comparison.Avalanche.TotalPaidPaise);
        Assert.Equal("2028-04-05", comparison.Avalanche.DebtFreeDate);

        var avSchedule = _reader.GetPreviewPaymentSchedule(strategy: "avalanche", limit: 120, offset: 0).Value!;
        VerifyScheduleConservation(avSchedule);
    }

    [Fact]
    public void PreviewInterestSavings_ZeroExtraMaxPaiseAndYearRollover_CalculateTruthfully()
    {
        var zeroResult = _reader.GetPreviewInterestSavings();
        Assert.True(zeroResult.IsValid);
        var zero = zeroResult.Value!;
        Assert.Equal("avalanche", zero.Strategy);
        Assert.Equal("0", zero.ExtraMonthlyPaymentPaise);
        Assert.Equal(17, zero.BaselinePayoffMonths);
        Assert.Equal(17, zero.AcceleratedPayoffMonths);
        Assert.Equal("2963693", zero.BaselineTotalInterestPaise);
        Assert.Equal("2963693", zero.AcceleratedTotalInterestPaise);
        Assert.Equal("0", zero.TotalInterestSavedPaise);
        Assert.Equal(0, zero.MonthsSaved);

        var extraResult = _reader.GetPreviewInterestSavings(
            extraMonthlyPaymentPaise: "500000",
            strategy: "avalanche",
            referenceDate: "2026-11-18");
        Assert.True(extraResult.IsValid);
        var extra = extraResult.Value!;
        Assert.Equal("INR", extra.Currency);
        Assert.Equal("avalanche", extra.Strategy);
        Assert.Equal("2026-11-18", extra.ReferenceDate);
        Assert.Equal("500000", extra.ExtraMonthlyPaymentPaise);
        Assert.Equal(17, extra.BaselinePayoffMonths);
        Assert.Equal("2963693", extra.BaselineTotalInterestPaise);
        Assert.Equal("2028-04-05", extra.BaselineDebtFreeDate);
        Assert.Equal(11, extra.AcceleratedPayoffMonths);
        Assert.Equal("1439739", extra.AcceleratedTotalInterestPaise);
        Assert.Equal("2027-10-05", extra.AcceleratedDebtFreeDate);
        Assert.Equal("1523954", extra.TotalInterestSavedPaise);
        Assert.Equal(6, extra.MonthsSaved);

        // Max 18-digit paise input exercises BigInteger precision without overflow.
        var maxScheduleResult = _reader.GetPreviewPaymentSchedule(
            strategy: "avalanche",
            extraMonthlyPaymentPaise: PreviewContractConstants.MaxValuePaise,
            limit: 24,
            offset: 0,
            referenceDate: "2100-12-15");
        Assert.True(maxScheduleResult.IsValid);
        var maxSchedule = maxScheduleResult.Value!;
        Assert.Equal(1, maxSchedule.TotalCount);
        Assert.Equal("2101-01-05", maxSchedule.DebtFreeDate);
        Assert.Equal("14000000", maxSchedule.TotalPrincipalPaise);
        Assert.Equal("280000", maxSchedule.TotalInterestPaise);
        Assert.Equal("14280000", maxSchedule.TotalPaidPaise);
        Assert.Equal("0", maxSchedule.Installments[0].RemainingBalancePaise);
        VerifyScheduleConservation(maxSchedule);
    }

    [Fact]
    public void AbsenceOfTokenGenerationCredentialPersistenceAndForbiddenBrands_Enforced()
    {
        var provenance = PreviewPayoffStrategyRead.DefaultProvenance;
        Assert.True(provenance.IsSynthetic);
        Assert.False(provenance.IsVerifiedSource);
        Assert.Equal("synthetic_preview", provenance.ProvenanceStatus);
        Assert.True(provenance.IsReadOnlyPreview);

        var sessionPolicy = PreviewPayoffStrategyRead.DefaultSessionSecurity;
        Assert.True(sessionPolicy.Enforced);
        Assert.Null(sessionPolicy.Session);
        Assert.Null(sessionPolicy.Token);
        Assert.False(sessionPolicy.AllowBearerTokens);
        Assert.False(sessionPolicy.AllowSessionCookies);
        Assert.False(sessionPolicy.AllowJwtTokens);

        var mutationPolicy = PreviewPayoffStrategyRead.DefaultMutationSecurity;
        Assert.True(mutationPolicy.Enforced);
        Assert.False(mutationPolicy.MutationsAllowed);
        Assert.False(mutationPolicy.SubscriptionsAllowed);
        Assert.False(mutationPolicy.AllowWriteTokens);
        Assert.False(mutationPolicy.CsrfSessionElevation);

        var schedule = _reader.GetPreviewPaymentSchedule(limit: 120).Value!;
        var strategies = _reader.GetPreviewPayoffStrategies(extraMonthlyPaymentPaise: "250000").Value!;
        var savings = _reader.GetPreviewInterestSavings(extraMonthlyPaymentPaise: "500000").Value!;

        // Ensure JSON payloads encode all paise fields as strings and contain zero forbidden tokens/brands.
        var payloads = new[]
        {
            JsonSerializer.Serialize(PreviewPayoffStrategyRead.DefaultFixtureDebts),
            JsonSerializer.Serialize(schedule),
            JsonSerializer.Serialize(strategies),
            JsonSerializer.Serialize(savings),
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

        // Verify no domain record exposes token/session/credential properties.
        string[] forbiddenMemberWords = ["token", "session", "password", "secret", "cookie", "jwt", "bearer"];
        Type[] domainTypes =
        [
            typeof(SyntheticPayoffDebtSeed),
            typeof(PaymentScheduleInstallment),
            typeof(PreviewPaymentScheduleResult),
            typeof(PayoffStrategyOutcome),
            typeof(PreviewPayoffStrategiesResult),
            typeof(PreviewInterestSavingsResult)
        ];

        foreach (var type in domainTypes)
        {
            foreach (var prop in type.GetProperties())
            {
                foreach (var word in forbiddenMemberWords)
                {
                    Assert.DoesNotContain(word, prop.Name, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Theory]
    [InlineData("", "INVALID_STRATEGY")]
    [InlineData("   ", "INVALID_STRATEGY")]
    [InlineData("SNOWBALL", "INVALID_STRATEGY")]
    [InlineData("custom", "INVALID_STRATEGY")]
    [InlineData("bearer jwt_token", "INVALID_STRATEGY")]
    [InlineData("hdfc", "INVALID_STRATEGY")]
    public void MalformedStrategy_ReturnsDeterministicErrorCode(string badStrategy, string expectedCode)
    {
        var scheduleResult = _reader.GetPreviewPaymentSchedule(strategy: badStrategy);
        Assert.False(scheduleResult.IsValid);
        Assert.NotNull(scheduleResult.Error);
        Assert.Equal(expectedCode, scheduleResult.Error.Code);
        Assert.Equal("strategy", scheduleResult.Error.Field);
        Assert.Equal("Strategy must be one of: snowball, avalanche.", scheduleResult.Error.Message);
        if (!string.IsNullOrWhiteSpace(badStrategy))
        {
            Assert.DoesNotContain(badStrategy.Trim(), scheduleResult.Error.Message, StringComparison.Ordinal);
        }
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(scheduleResult.Error.Message));

        var savingsResult = _reader.GetPreviewInterestSavings(strategy: badStrategy);
        Assert.False(savingsResult.IsValid);
        Assert.Equal(expectedCode, savingsResult.Error!.Code);
        Assert.Equal("strategy", savingsResult.Error.Field);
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
    public void MalformedExtraMonthlyPaymentPaise_ReturnsDeterministicErrorCode(string badPaise)
    {
        var scheduleResult = _reader.GetPreviewPaymentSchedule(extraMonthlyPaymentPaise: badPaise);
        Assert.False(scheduleResult.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", scheduleResult.Error!.Code);
        Assert.Equal("extraMonthlyPaymentPaise", scheduleResult.Error.Field);
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(scheduleResult.Error.Message));

        var strategiesResult = _reader.GetPreviewPayoffStrategies(extraMonthlyPaymentPaise: badPaise);
        Assert.False(strategiesResult.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", strategiesResult.Error!.Code);
        Assert.Equal("extraMonthlyPaymentPaise", strategiesResult.Error.Field);

        var savingsResult = _reader.GetPreviewInterestSavings(extraMonthlyPaymentPaise: badPaise);
        Assert.False(savingsResult.IsValid);
        Assert.Equal("INVALID_PAISE_AMOUNT", savingsResult.Error!.Code);
        Assert.Equal("extraMonthlyPaymentPaise", savingsResult.Error.Field);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2026-02-30")]
    [InlineData("2026-13-45")]
    [InlineData("2026/10/01")]
    [InlineData("1899-12-31")]
    [InlineData("2101-01-01")]
    [InlineData("not-a-date")]
    public void MalformedReferenceDate_ReturnsDeterministicErrorCode(string badDate)
    {
        var scheduleResult = _reader.GetPreviewPaymentSchedule(referenceDate: badDate);
        Assert.False(scheduleResult.IsValid);
        Assert.Equal("INVALID_CALENDAR_DATE", scheduleResult.Error!.Code);
        Assert.Equal("referenceDate", scheduleResult.Error.Field);
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(scheduleResult.Error.Message));

        var strategiesResult = _reader.GetPreviewPayoffStrategies(referenceDate: badDate);
        Assert.False(strategiesResult.IsValid);
        Assert.Equal("INVALID_CALENDAR_DATE", strategiesResult.Error!.Code);
        Assert.Equal("referenceDate", strategiesResult.Error.Field);

        var savingsResult = _reader.GetPreviewInterestSavings(referenceDate: badDate);
        Assert.False(savingsResult.IsValid);
        Assert.Equal("INVALID_CALENDAR_DATE", savingsResult.Error!.Code);
        Assert.Equal("referenceDate", savingsResult.Error.Field);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(121)]
    [InlineData(999)]
    public void OutOfBoundsLimit_ReturnsDeterministicErrorCode(int badLimit)
    {
        var result = _reader.GetPreviewPaymentSchedule(limit: badLimit);
        Assert.False(result.IsValid);
        Assert.Equal("INVALID_LIMIT", result.Error!.Code);
        Assert.Equal("limit", result.Error.Field);
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(result.Error.Message));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1001)]
    [InlineData(5000)]
    public void OutOfBoundsOffset_ReturnsDeterministicErrorCode(int badOffset)
    {
        var result = _reader.GetPreviewPaymentSchedule(offset: badOffset);
        Assert.False(result.IsValid);
        Assert.Equal("INVALID_OFFSET", result.Error!.Code);
        Assert.Equal("offset", result.Error.Field);
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(result.Error.Message));
    }

    [Fact]
    public void GraphQLSchemaRegistration_PayoffScheduleStrategiesAndSavingsExposedInDFBE040()
    {
        var queryMethods = typeof(Query).GetMethods().Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("PreviewPaymentSchedule", queryMethods);
        Assert.Contains("PreviewPayoffStrategies", queryMethods);
        Assert.Contains("PreviewInterestSavings", queryMethods);
    }

    private static void VerifyScheduleConservation(PreviewPaymentScheduleResult schedule)
    {
        Assert.Matches(PaiseRegex, schedule.TotalPrincipalPaise);
        Assert.Matches(PaiseRegex, schedule.TotalInterestPaise);
        Assert.Matches(PaiseRegex, schedule.TotalPaidPaise);

        var initialPrincipal = BigInteger.Parse(PreviewPayoffStrategyConstants.InitialTotalPrincipalPaise, CultureInfo.InvariantCulture);
        var prevRemaining = initialPrincipal;
        var sumPrincipal = BigInteger.Zero;
        var sumInterest = BigInteger.Zero;
        var sumTotal = BigInteger.Zero;

        for (var i = 0; i < schedule.Installments.Count; i++)
        {
            var inst = schedule.Installments[i];
            Assert.Equal(i + 1, inst.InstallmentNumber);
            Assert.EndsWith("-05", inst.DueDate, StringComparison.Ordinal);
            Assert.Matches(PaiseRegex, inst.PrincipalPaise);
            Assert.Matches(PaiseRegex, inst.InterestPaise);
            Assert.Matches(PaiseRegex, inst.TotalPaise);
            Assert.Matches(PaiseRegex, inst.RemainingBalancePaise);

            var principal = BigInteger.Parse(inst.PrincipalPaise, CultureInfo.InvariantCulture);
            var interest = BigInteger.Parse(inst.InterestPaise, CultureInfo.InvariantCulture);
            var total = BigInteger.Parse(inst.TotalPaise, CultureInfo.InvariantCulture);
            var remaining = BigInteger.Parse(inst.RemainingBalancePaise, CultureInfo.InvariantCulture);

            Assert.Equal(principal + interest, total);
            Assert.Equal(prevRemaining - principal, remaining);

            prevRemaining = remaining;
            sumPrincipal += principal;
            sumInterest += interest;
            sumTotal += total;
        }

        Assert.Equal(BigInteger.Zero, prevRemaining);
        Assert.Equal(initialPrincipal, sumPrincipal);
        Assert.Equal(sumPrincipal.ToString(CultureInfo.InvariantCulture), schedule.TotalPrincipalPaise);
        Assert.Equal(sumInterest.ToString(CultureInfo.InvariantCulture), schedule.TotalInterestPaise);
        Assert.Equal((sumPrincipal + sumInterest).ToString(CultureInfo.InvariantCulture), schedule.TotalPaidPaise);
        Assert.Equal(sumTotal, sumPrincipal + sumInterest);
    }
}
