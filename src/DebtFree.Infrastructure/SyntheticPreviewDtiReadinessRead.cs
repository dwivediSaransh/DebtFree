namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic DTI ratio readiness previews
/// computed with exact BigInteger basis-point arithmetic and zero persistence, mutations, or auth side-effects.
/// </summary>
public sealed class SyntheticPreviewDtiReadinessRead : IPreviewDtiReadinessRead
{
    private readonly PreviewFinancialHealthRead _reader = new();

    public PreviewValidationResult<PreviewDtiReadinessResult> GetPreviewDtiReadiness(
        string? scenario = null,
        string? monthlyIncomePaise = null,
        string? monthlyObligationsPaise = null) =>
        SanitizeResult(
            _reader.GetPreviewDtiReadiness(scenario, monthlyIncomePaise, monthlyObligationsPaise),
            "Invalid previewDtiReadiness query parameter.");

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
