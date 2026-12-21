namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for bounded synthetic payment schedule and EMI installment previews.
/// </summary>
public interface IPreviewPaymentScheduleRead
{
    PreviewValidationResult<PreviewPaymentScheduleResult> GetPreviewPaymentSchedule(
        string? strategy = null,
        string? extraMonthlyPaymentPaise = null,
        int? limit = null,
        int? offset = null,
        string? referenceDate = null);
}
