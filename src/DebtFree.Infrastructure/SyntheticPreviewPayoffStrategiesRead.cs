namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic payoff strategy comparisons and extra-payment savings simulations
/// computed with exact integer-paise arithmetic and zero persistence, mutations, or auth side-effects.
/// </summary>
public sealed class SyntheticPreviewPayoffStrategiesRead : IPreviewPayoffStrategiesRead
{
    private readonly PreviewPayoffStrategyRead _reader = new();

    public PreviewValidationResult<PreviewPayoffStrategiesResult> GetPreviewPayoffStrategies(
        string? extraMonthlyPaymentPaise = null,
        string? referenceDate = null) =>
        SanitizeResult(
            _reader.GetPreviewPayoffStrategies(extraMonthlyPaymentPaise, referenceDate),
            "Invalid previewPayoffStrategies query parameter.");

    public PreviewValidationResult<PreviewInterestSavingsResult> GetPreviewInterestSavings(
        string? extraMonthlyPaymentPaise = null,
        string? strategy = null,
        string? referenceDate = null) =>
        SanitizeResult(
            _reader.GetPreviewInterestSavings(extraMonthlyPaymentPaise, strategy, referenceDate),
            "Invalid previewInterestSavings query parameter.");

    private static PreviewValidationResult<T> SanitizeResult<T>(
        PreviewValidationResult<T> result,
        string fallbackMessage)
    {
        if (result.IsValid)
        {
            return result;
        }

        var error = result.Error!;
        var safeMessage = PreviewQueryValidation.IsClientSafeErrorMessage(error.Message)
            ? error.Message
            : fallbackMessage;

        return PreviewValidationResult<T>.Failure(error.Code, safeMessage, error.Field);
    }
}
