namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for synthetic payoff strategy comparisons and extra-payment interest savings simulations.
/// </summary>
public interface IPreviewPayoffStrategiesRead
{
    PreviewValidationResult<PreviewPayoffStrategiesResult> GetPreviewPayoffStrategies(
        string? extraMonthlyPaymentPaise = null,
        string? referenceDate = null);

    PreviewValidationResult<PreviewInterestSavingsResult> GetPreviewInterestSavings(
        string? extraMonthlyPaymentPaise = null,
        string? strategy = null,
        string? referenceDate = null);
}
