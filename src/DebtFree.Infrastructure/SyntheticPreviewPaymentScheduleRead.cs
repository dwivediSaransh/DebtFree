namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic payment schedule and EMI installment previews
/// computed with exact integer-paise arithmetic and zero persistence, mutations, or auth side-effects.
/// </summary>
public sealed class SyntheticPreviewPaymentScheduleRead : IPreviewPaymentScheduleRead
{
    private readonly PreviewPayoffStrategyRead _reader = new();

    public PreviewValidationResult<PreviewPaymentScheduleResult> GetPreviewPaymentSchedule(
        string? strategy = null,
        string? extraMonthlyPaymentPaise = null,
        int? limit = null,
        int? offset = null,
        string? referenceDate = null)
    {
        var result = _reader.GetPreviewPaymentSchedule(
            strategy,
            extraMonthlyPaymentPaise,
            limit,
            offset,
            referenceDate);
        if (result.IsValid)
        {
            return result;
        }

        var error = result.Error!;
        var safeMessage = PreviewQueryValidation.IsClientSafeErrorMessage(error.Message)
            ? error.Message
            : "Invalid previewPaymentSchedule query parameter.";

        return PreviewValidationResult<PreviewPaymentScheduleResult>.Failure(
            error.Code,
            safeMessage,
            error.Field);
    }
}
