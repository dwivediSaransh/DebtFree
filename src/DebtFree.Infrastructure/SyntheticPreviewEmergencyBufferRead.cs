namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic emergency safety buffer previews
/// computed with exact BigInteger integer-paise arithmetic and zero persistence, mutations, or auth side-effects.
/// </summary>
public sealed class SyntheticPreviewEmergencyBufferRead : IPreviewEmergencyBufferRead
{
    private readonly PreviewFinancialHealthRead _reader = new();

    public PreviewValidationResult<PreviewEmergencyBufferResult> GetPreviewEmergencyBuffer(
        string? scenario = null,
        string? liquidReservePaise = null,
        string? monthlyEssentialPaise = null,
        int? targetMonths = null) =>
        SanitizeResult(
            _reader.GetPreviewEmergencyBuffer(scenario, liquidReservePaise, monthlyEssentialPaise, targetMonths),
            "Invalid previewEmergencyBuffer query parameter.");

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
