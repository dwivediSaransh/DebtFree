namespace DebtFree.Api;

using DebtFree.Application;
using DebtFree.Domain;
using HotChocolate;

public class Query
{
    public Overview Overview([Service] IOverviewService service) => service.GetOverview();

    public PreviewSourcePage PreviewSources(
        [Service] IPreviewSourcesRead service,
        int? limit = null,
        int? offset = null)
    {
        var result = service.GetPreviewSources(limit, offset);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewSourceDetail? PreviewSourceById(
        [Service] IPreviewSourcesRead service,
        string id)
    {
        var result = service.GetPreviewSourceById(id);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value;
    }

    public PreviewUpcomingDueResult PreviewUpcomingDue(
        [Service] IPreviewUpcomingDueRead service,
        int? limit = null,
        string? referenceDate = null,
        string? scenario = null)
    {
        var result = service.GetPreviewUpcomingDue(limit, referenceDate, scenario);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewActivityPage PreviewActivity(
        [Service] IPreviewActivityRead service,
        int? limit = null,
        int? offset = null,
        string? sortOrder = null,
        string? scenario = null)
    {
        var result = service.GetPreviewActivity(limit, offset, sortOrder, scenario);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewDraftValidationResult ValidateDebtEntryDraftPreview(
        string? label = null,
        string? amountPaise = null,
        string? dueDate = null,
        string? currency = "INR")
    {
        return PreviewDraftValidation.ValidateDraft(label, amountPaise, dueDate, currency);
    }

    public PreviewPayoffSummaryResult PreviewPayoffSummary(
        [Service] IPreviewPayoffSummaryRead service,
        string? scenario = "sample_aggregate",
        bool? includeDrafts = true,
        string? referenceDate = "2026-11-18")
    {
        var result = service.GetPreviewPayoffSummary(scenario, includeDrafts, referenceDate);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewAccountCapabilities PreviewAccountCapabilities(
        [Service] IPreviewAccountCapabilitiesRead service)
    {
        var result = service.GetPreviewAccountCapabilities();
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewConsentDisclosures PreviewConsentDisclosures(
        [Service] IPreviewConsentDisclosuresRead service,
        string? category = null)
    {
        var result = service.GetPreviewConsentDisclosures(category);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewSupportedLocales PreviewSupportedLocales(
        [Service] IPreviewSupportedLocalesRead service,
        string? locale = null)
    {
        var result = service.GetPreviewSupportedLocales(locale);
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewSignedOutBoundary PreviewSignedOutBoundary(
        [Service] IPreviewSignedOutBoundaryRead service)
    {
        var result = service.GetPreviewSignedOutBoundary();
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    public PreviewPaymentScheduleResult PreviewPaymentSchedule(
        [Service] IPreviewPaymentScheduleRead service,
        string? strategy = PreviewPayoffStrategyConstants.DefaultScheduleStrategy,
        string? extraMonthlyPaymentPaise = PreviewPayoffStrategyConstants.DefaultExtraMonthlyPaymentPaise,
        int? limit = PreviewPayoffStrategyConstants.DefaultLimit,
        int? offset = PreviewPayoffStrategyConstants.DefaultOffset,
        string? referenceDate = PreviewPayoffStrategyConstants.DefaultReferenceDate)
    {
        var result = service.GetPreviewPaymentSchedule(
            strategy,
            extraMonthlyPaymentPaise,
            limit,
            offset,
            referenceDate);
        return UnwrapOrThrow(result);
    }

    public PreviewPayoffStrategiesResult PreviewPayoffStrategies(
        [Service] IPreviewPayoffStrategiesRead service,
        string? extraMonthlyPaymentPaise = PreviewPayoffStrategyConstants.DefaultExtraMonthlyPaymentPaise,
        string? referenceDate = PreviewPayoffStrategyConstants.DefaultReferenceDate) =>
        UnwrapOrThrow(service.GetPreviewPayoffStrategies(extraMonthlyPaymentPaise, referenceDate));

    public PreviewInterestSavingsResult PreviewInterestSavings(
        [Service] IPreviewPayoffStrategiesRead service,
        string? extraMonthlyPaymentPaise = PreviewPayoffStrategyConstants.DefaultExtraMonthlyPaymentPaise,
        string? strategy = PreviewPayoffStrategyConstants.DefaultSavingsStrategy,
        string? referenceDate = PreviewPayoffStrategyConstants.DefaultReferenceDate) =>
        UnwrapOrThrow(service.GetPreviewInterestSavings(extraMonthlyPaymentPaise, strategy, referenceDate));

    public PreviewDtiReadinessResult PreviewDtiReadiness(
        [Service] IPreviewDtiReadinessRead service,
        string? scenario = PreviewFinancialHealthConstants.DefaultDtiScenario,
        string? monthlyIncomePaise = null,
        string? monthlyObligationsPaise = null) =>
        UnwrapOrThrow(service.GetPreviewDtiReadiness(scenario, monthlyIncomePaise, monthlyObligationsPaise));

    public PreviewEmergencyBufferResult PreviewEmergencyBuffer(
        [Service] IPreviewEmergencyBufferRead service,
        string? scenario = PreviewFinancialHealthConstants.DefaultBufferScenario,
        string? liquidReservePaise = null,
        string? monthlyEssentialPaise = null,
        int? targetMonths = PreviewFinancialHealthConstants.DefaultTargetMonths) =>
        UnwrapOrThrow(service.GetPreviewEmergencyBuffer(
            scenario,
            liquidReservePaise,
            monthlyEssentialPaise,
            targetMonths));

    private static T UnwrapOrThrow<T>(PreviewValidationResult<T> result)
    {
        if (!result.IsValid)
        {
            throw CreateValidationException(result.Error!);
        }

        return result.Value!;
    }

    private static GraphQLException CreateValidationException(PreviewValidationError error) =>
        new(ErrorBuilder.New()
            .SetMessage(error.Message)
            .SetCode(error.Code)
            .SetExtension("field", error.Field)
            .Build());
}
