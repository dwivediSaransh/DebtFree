namespace DebtFree.Application;

using System.Globalization;
using System.Numerics;
using DebtFree.Domain;

/// <summary>
/// Pure application port for synthetic payment schedule, payoff strategy comparison, and extra-payment savings projections.
/// </summary>
public interface IPreviewPayoffStrategyRead
{
    PreviewValidationResult<PreviewPaymentScheduleResult> GetPreviewPaymentSchedule(
        string? strategy = null,
        string? extraMonthlyPaymentPaise = null,
        int? limit = null,
        int? offset = null,
        string? referenceDate = null);

    PreviewValidationResult<PreviewPayoffStrategiesResult> GetPreviewPayoffStrategies(
        string? extraMonthlyPaymentPaise = null,
        string? referenceDate = null);

    PreviewValidationResult<PreviewInterestSavingsResult> GetPreviewInterestSavings(
        string? extraMonthlyPaymentPaise = null,
        string? strategy = null,
        string? referenceDate = null);

    PreviewValidationResult<string> ValidateStrategy(
        string? strategy,
        string defaultStrategy = PreviewPayoffStrategyConstants.DefaultScheduleStrategy,
        string fieldName = "strategy");

    PreviewValidationResult<string> ValidateExtraMonthlyPaymentPaise(
        string? extraMonthlyPaymentPaise,
        string fieldName = "extraMonthlyPaymentPaise");

    PreviewValidationResult<string> ValidateReferenceDate(
        string? referenceDate,
        string fieldName = "referenceDate");

    PreviewValidationResult<int> ValidateLimit(int? limit, string fieldName = "limit");

    PreviewValidationResult<int> ValidateOffset(int? offset, string fieldName = "offset");
}

/// <summary>
/// Pure integer-paise calculation reader and validator for synthetic payment schedules and payoff strategy comparisons.
/// Zero floating-point math, zero persistence, and zero token generation.
/// </summary>
public class PreviewPayoffStrategyRead : IPreviewPayoffStrategyRead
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

    private sealed record SimulationSummary(
        string Strategy,
        string OrderingRule,
        IReadOnlyList<PaymentScheduleInstallment> Installments,
        BigInteger TotalPrincipal,
        BigInteger TotalInterest,
        BigInteger TotalPaid,
        string DebtFreeDate);

    public static readonly IReadOnlyList<SyntheticPayoffDebtSeed> DefaultFixtureDebts = Array.AsReadOnly(
    [
        new SyntheticPayoffDebtSeed(
            Id: "fixture-personal-micro",
            Label: "Simulated Micro Loan (Fixture)",
            Category: "Personal Loan",
            Currency: PreviewPayoffStrategyConstants.DefaultCurrency,
            BalancePaise: "3000000",
            MinimumDuePaise: "200000",
            AnnualRateBasisPoints: 1000,
            AnnualRateLabel: "10.0% p.a.",
            IsSynthetic: true,
            IsVerifiedSource: false),
        new SyntheticPayoffDebtSeed(
            Id: "fixture-credit-card",
            Label: "Simulated Credit Card Balance (Fixture)",
            Category: "Unsecured Credit",
            Currency: PreviewPayoffStrategyConstants.DefaultCurrency,
            BalancePaise: "5000000",
            MinimumDuePaise: "300000",
            AnnualRateBasisPoints: 4200,
            AnnualRateLabel: "42.0% APR",
            IsSynthetic: true,
            IsVerifiedSource: false),
        new SyntheticPayoffDebtSeed(
            Id: "fixture-consumer-line",
            Label: "Simulated Consumer Line (Fixture)",
            Category: "Consumer Line",
            Currency: PreviewPayoffStrategyConstants.DefaultCurrency,
            BalancePaise: "6000000",
            MinimumDuePaise: "500000",
            AnnualRateBasisPoints: 1600,
            AnnualRateLabel: "16.0% p.a.",
            IsSynthetic: true,
            IsVerifiedSource: false)
    ]);

    public static readonly SyntheticProvenanceInfo DefaultProvenance = new(
        IsSynthetic: true,
        IsVerifiedSource: false,
        ProvenanceStatus: PreviewPayoffStrategyConstants.ProvenanceStatus,
        IsReadOnlyPreview: true,
        Notes: "All payoff schedules, strategy metrics, and savings simulations operate exclusively on immutable in-memory synthetic fixtures. No real customer debts, bank accounts, or external providers are modeled.");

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

    public PreviewValidationResult<PreviewPaymentScheduleResult> GetPreviewPaymentSchedule(
        string? strategy = null,
        string? extraMonthlyPaymentPaise = null,
        int? limit = null,
        int? offset = null,
        string? referenceDate = null)
    {
        var strategyResult = ValidateStrategy(strategy, PreviewPayoffStrategyConstants.DefaultScheduleStrategy);
        if (!strategyResult.IsValid)
        {
            return FailureFrom<PreviewPaymentScheduleResult>(strategyResult.Error!);
        }

        var extraResult = ValidateExtraMonthlyPaymentPaise(extraMonthlyPaymentPaise);
        if (!extraResult.IsValid)
        {
            return FailureFrom<PreviewPaymentScheduleResult>(extraResult.Error!);
        }

        var limitResult = ValidateLimit(limit);
        if (!limitResult.IsValid)
        {
            return FailureFrom<PreviewPaymentScheduleResult>(limitResult.Error!);
        }

        var offsetResult = ValidateOffset(offset);
        if (!offsetResult.IsValid)
        {
            return FailureFrom<PreviewPaymentScheduleResult>(offsetResult.Error!);
        }

        var dateResult = ValidateReferenceDate(referenceDate);
        if (!dateResult.IsValid)
        {
            return FailureFrom<PreviewPaymentScheduleResult>(dateResult.Error!);
        }

        var extraPaise = BigInteger.Parse(extraResult.Value!, CultureInfo.InvariantCulture);
        var simulation = Simulate(strategyResult.Value!, extraPaise, dateResult.Value!);

        var effectiveLimit = limitResult.Value;
        var effectiveOffset = offsetResult.Value;
        var totalCount = simulation.Installments.Count;

        var pageItems = effectiveOffset >= totalCount
            ? Array.Empty<PaymentScheduleInstallment>()
            : simulation.Installments
                .Skip(effectiveOffset)
                .Take(effectiveLimit)
                .ToArray();

        var hasMore = effectiveOffset + pageItems.Length < totalCount;

        var result = new PreviewPaymentScheduleResult(
            Currency: PreviewPayoffStrategyConstants.DefaultCurrency,
            Strategy: strategyResult.Value!,
            ExtraMonthlyPaymentPaise: extraResult.Value!,
            ReferenceDate: dateResult.Value!,
            Installments: Array.AsReadOnly(pageItems),
            InstallmentCount: pageItems.Length,
            TotalCount: totalCount,
            Limit: effectiveLimit,
            Offset: effectiveOffset,
            HasMore: hasMore,
            TotalPrincipalPaise: simulation.TotalPrincipal.ToString(CultureInfo.InvariantCulture),
            TotalInterestPaise: simulation.TotalInterest.ToString(CultureInfo.InvariantCulture),
            TotalPaidPaise: simulation.TotalPaid.ToString(CultureInfo.InvariantCulture),
            DebtFreeDate: simulation.DebtFreeDate,
            IsSynthetic: true,
            IsVerifiedSource: false,
            IsReadOnlyPreview: true,
            ProvenanceStatus: PreviewPayoffStrategyConstants.ProvenanceStatus,
            BoundaryNotice: PreviewPayoffStrategyConstants.BoundaryNotice,
            RecommendationNotice: PreviewPayoffStrategyConstants.RecommendationNotice);

        return PreviewValidationResult<PreviewPaymentScheduleResult>.Success(result);
    }

    public PreviewValidationResult<PreviewPayoffStrategiesResult> GetPreviewPayoffStrategies(
        string? extraMonthlyPaymentPaise = null,
        string? referenceDate = null)
    {
        var extraResult = ValidateExtraMonthlyPaymentPaise(extraMonthlyPaymentPaise);
        if (!extraResult.IsValid)
        {
            return FailureFrom<PreviewPayoffStrategiesResult>(extraResult.Error!);
        }

        var dateResult = ValidateReferenceDate(referenceDate);
        if (!dateResult.IsValid)
        {
            return FailureFrom<PreviewPayoffStrategiesResult>(dateResult.Error!);
        }

        var extraPaise = BigInteger.Parse(extraResult.Value!, CultureInfo.InvariantCulture);
        var snowballSim = Simulate(PreviewPayoffStrategyConstants.StrategySnowball, extraPaise, dateResult.Value!);
        var avalancheSim = Simulate(PreviewPayoffStrategyConstants.StrategyAvalanche, extraPaise, dateResult.Value!);

        var interestDifference = BigInteger.Abs(snowballSim.TotalInterest - avalancheSim.TotalInterest);
        var monthsDifference = Math.Abs(snowballSim.Installments.Count - avalancheSim.Installments.Count);

        var result = new PreviewPayoffStrategiesResult(
            Currency: PreviewPayoffStrategyConstants.DefaultCurrency,
            ReferenceDate: dateResult.Value!,
            ExtraMonthlyPaymentPaise: extraResult.Value!,
            Snowball: ToOutcome(snowballSim),
            Avalanche: ToOutcome(avalancheSim),
            InterestDifferencePaise: interestDifference.ToString(CultureInfo.InvariantCulture),
            MonthsDifference: monthsDifference,
            IsSynthetic: true,
            IsVerifiedSource: false,
            IsReadOnlyPreview: true,
            ProvenanceStatus: PreviewPayoffStrategyConstants.ProvenanceStatus,
            BoundaryNotice: PreviewPayoffStrategyConstants.BoundaryNotice,
            RecommendationNotice: PreviewPayoffStrategyConstants.RecommendationNotice);

        return PreviewValidationResult<PreviewPayoffStrategiesResult>.Success(result);
    }

    public PreviewValidationResult<PreviewInterestSavingsResult> GetPreviewInterestSavings(
        string? extraMonthlyPaymentPaise = null,
        string? strategy = null,
        string? referenceDate = null)
    {
        var extraResult = ValidateExtraMonthlyPaymentPaise(extraMonthlyPaymentPaise);
        if (!extraResult.IsValid)
        {
            return FailureFrom<PreviewInterestSavingsResult>(extraResult.Error!);
        }

        var strategyResult = ValidateStrategy(strategy, PreviewPayoffStrategyConstants.DefaultSavingsStrategy);
        if (!strategyResult.IsValid)
        {
            return FailureFrom<PreviewInterestSavingsResult>(strategyResult.Error!);
        }

        var dateResult = ValidateReferenceDate(referenceDate);
        if (!dateResult.IsValid)
        {
            return FailureFrom<PreviewInterestSavingsResult>(dateResult.Error!);
        }

        var extraPaise = BigInteger.Parse(extraResult.Value!, CultureInfo.InvariantCulture);
        var baseline = Simulate(strategyResult.Value!, BigInteger.Zero, dateResult.Value!);
        var accelerated = extraPaise == BigInteger.Zero
            ? baseline
            : Simulate(strategyResult.Value!, extraPaise, dateResult.Value!);

        var interestSaved = BigInteger.Max(BigInteger.Zero, baseline.TotalInterest - accelerated.TotalInterest);
        var monthsSaved = Math.Max(0, baseline.Installments.Count - accelerated.Installments.Count);

        var result = new PreviewInterestSavingsResult(
            Currency: PreviewPayoffStrategyConstants.DefaultCurrency,
            Strategy: strategyResult.Value!,
            ReferenceDate: dateResult.Value!,
            ExtraMonthlyPaymentPaise: extraResult.Value!,
            BaselinePayoffMonths: baseline.Installments.Count,
            BaselineTotalInterestPaise: baseline.TotalInterest.ToString(CultureInfo.InvariantCulture),
            BaselineDebtFreeDate: baseline.DebtFreeDate,
            AcceleratedPayoffMonths: accelerated.Installments.Count,
            AcceleratedTotalInterestPaise: accelerated.TotalInterest.ToString(CultureInfo.InvariantCulture),
            AcceleratedDebtFreeDate: accelerated.DebtFreeDate,
            TotalInterestSavedPaise: interestSaved.ToString(CultureInfo.InvariantCulture),
            MonthsSaved: monthsSaved,
            IsSynthetic: true,
            IsVerifiedSource: false,
            IsReadOnlyPreview: true,
            ProvenanceStatus: PreviewPayoffStrategyConstants.ProvenanceStatus,
            BoundaryNotice: PreviewPayoffStrategyConstants.BoundaryNotice,
            RecommendationNotice: PreviewPayoffStrategyConstants.RecommendationNotice);

        return PreviewValidationResult<PreviewInterestSavingsResult>.Success(result);
    }

    public PreviewValidationResult<string> ValidateStrategy(
        string? strategy,
        string defaultStrategy = PreviewPayoffStrategyConstants.DefaultScheduleStrategy,
        string fieldName = "strategy")
    {
        if (strategy is null)
        {
            return PreviewValidationResult<string>.Success(defaultStrategy);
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

    public PreviewValidationResult<string> ValidateExtraMonthlyPaymentPaise(
        string? extraMonthlyPaymentPaise,
        string fieldName = "extraMonthlyPaymentPaise")
    {
        if (extraMonthlyPaymentPaise is null)
        {
            return PreviewValidationResult<string>.Success(
                PreviewPayoffStrategyConstants.DefaultExtraMonthlyPaymentPaise);
        }

        var paiseCheck = PreviewQueryValidation.ValidatePaise(
            extraMonthlyPaymentPaise,
            allowNull: false,
            fieldName: fieldName);

        if (!paiseCheck.IsValid)
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_PAISE_AMOUNT",
                "Monetary value must be a non-negative integer paise string up to 18 digits without leading zeros or decimals.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(paiseCheck.Value!);
    }

    public PreviewValidationResult<string> ValidateReferenceDate(
        string? referenceDate,
        string fieldName = "referenceDate")
    {
        if (referenceDate is null)
        {
            return PreviewValidationResult<string>.Success(PreviewPayoffStrategyConstants.DefaultReferenceDate);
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

    public PreviewValidationResult<int> ValidateLimit(int? limit, string fieldName = "limit")
    {
        var effective = limit ?? PreviewPayoffStrategyConstants.DefaultLimit;
        if (effective < PreviewPayoffStrategyConstants.MinLimit
            || effective > PreviewPayoffStrategyConstants.MaxLimit)
        {
            return PreviewValidationResult<int>.Failure(
                "INVALID_LIMIT",
                $"Limit must be between {PreviewPayoffStrategyConstants.MinLimit} and {PreviewPayoffStrategyConstants.MaxLimit}.",
                fieldName);
        }

        return PreviewValidationResult<int>.Success(effective);
    }

    public PreviewValidationResult<int> ValidateOffset(int? offset, string fieldName = "offset")
    {
        var effective = offset ?? PreviewPayoffStrategyConstants.DefaultOffset;
        if (effective < PreviewPayoffStrategyConstants.MinOffset
            || effective > PreviewPayoffStrategyConstants.MaxOffset)
        {
            return PreviewValidationResult<int>.Failure(
                "INVALID_OFFSET",
                $"Offset must be between {PreviewPayoffStrategyConstants.MinOffset} and {PreviewPayoffStrategyConstants.MaxOffset}.",
                fieldName);
        }

        return PreviewValidationResult<int>.Success(effective);
    }

    private static PreviewValidationResult<T> FailureFrom<T>(PreviewValidationError error) =>
        PreviewValidationResult<T>.Failure(error.Code, error.Message, error.Field);

    private static PayoffStrategyOutcome ToOutcome(SimulationSummary summary) => new(
        Strategy: summary.Strategy,
        OrderingRule: summary.OrderingRule,
        PayoffMonths: summary.Installments.Count,
        TotalInterestPaise: summary.TotalInterest.ToString(CultureInfo.InvariantCulture),
        TotalPrincipalPaise: summary.TotalPrincipal.ToString(CultureInfo.InvariantCulture),
        TotalPaidPaise: summary.TotalPaid.ToString(CultureInfo.InvariantCulture),
        DebtFreeDate: summary.DebtFreeDate);

    private static SimulationSummary Simulate(
        string strategy,
        BigInteger extraMonthlyPaymentPaise,
        string referenceDate)
    {
        var refDate = DateOnly.ParseExact(referenceDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var debts = DefaultFixtureDebts.Select(seed => new MutableDebtState(seed)).ToArray();

        BigInteger baseBudget = BigInteger.Zero;
        foreach (var debt in debts)
        {
            baseBudget += debt.MinimumDue;
        }

        var monthlyBudget = baseBudget + extraMonthlyPaymentPaise;
        var installments = new List<PaymentScheduleInstallment>();
        var totalPrincipal = BigInteger.Zero;
        var totalInterest = BigInteger.Zero;

        var dueYear = refDate.Year;
        var dueMonth = refDate.Month;
        var monthNumber = 0;

        while (debts.Any(d => d.Balance > BigInteger.Zero)
               && monthNumber < PreviewPayoffStrategyConstants.MaxMonths)
        {
            monthNumber++;
            dueMonth++;
            if (dueMonth > 12)
            {
                dueMonth = 1;
                dueYear++;
            }

            var dueDate = new DateOnly(dueYear, dueMonth, PreviewPayoffStrategyConstants.InstallmentDueDayOfMonth)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var remainingBudget = monthlyBudget;
            var monthPrincipal = BigInteger.Zero;
            var monthInterest = BigInteger.Zero;

            // Step 1: Compute monthly integer-paise interest for each active debt.
            foreach (var debt in debts)
            {
                debt.UnpaidInterest = debt.Balance > BigInteger.Zero
                    ? (debt.Balance * debt.AnnualRateBasisPoints + 60000) / 120000
                    : BigInteger.Zero;
            }

            // Step 2: Apply minimum due (capped at remaining balance + accrued interest) per active debt.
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
                monthPrincipal += paidPrincipal;
            }

            // Step 3: Sort active debts according to strategy ordering rules.
            var activeDebts = debts
                .Where(d => d.Balance > BigInteger.Zero || d.UnpaidInterest > BigInteger.Zero)
                .ToList();

            activeDebts.Sort((a, b) => CompareDebts(a, b, strategy));

            // Step 4: Roll freed minimums + extra budget across sorted active debts.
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
                monthPrincipal += paidPrincipal;
            }

            var remainingBalance = BigInteger.Zero;
            foreach (var debt in debts)
            {
                remainingBalance += debt.Balance;
            }

            var monthTotal = monthPrincipal + monthInterest;
            totalPrincipal += monthPrincipal;
            totalInterest += monthInterest;

            installments.Add(new PaymentScheduleInstallment(
                InstallmentNumber: monthNumber,
                DueDate: dueDate,
                PrincipalPaise: monthPrincipal.ToString(CultureInfo.InvariantCulture),
                InterestPaise: monthInterest.ToString(CultureInfo.InvariantCulture),
                TotalPaise: monthTotal.ToString(CultureInfo.InvariantCulture),
                RemainingBalancePaise: remainingBalance.ToString(CultureInfo.InvariantCulture)));
        }

        var orderingRule = string.Equals(strategy, PreviewPayoffStrategyConstants.StrategyAvalanche, StringComparison.Ordinal)
            ? PreviewPayoffStrategyConstants.OrderingRuleAvalanche
            : PreviewPayoffStrategyConstants.OrderingRuleSnowball;

        var debtFreeDate = installments.Count > 0
            ? installments[^1].DueDate
            : referenceDate;

        return new SimulationSummary(
            Strategy: strategy,
            OrderingRule: orderingRule,
            Installments: Array.AsReadOnly(installments.ToArray()),
            TotalPrincipal: totalPrincipal,
            TotalInterest: totalInterest,
            TotalPaid: totalPrincipal + totalInterest,
            DebtFreeDate: debtFreeDate);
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
}
