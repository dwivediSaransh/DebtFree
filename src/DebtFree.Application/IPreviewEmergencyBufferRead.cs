namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for synthetic emergency safety buffer previews.
/// </summary>
public interface IPreviewEmergencyBufferRead
{
    PreviewValidationResult<PreviewEmergencyBufferResult> GetPreviewEmergencyBuffer(
        string? scenario = null,
        string? liquidReservePaise = null,
        string? monthlyEssentialPaise = null,
        int? targetMonths = null);
}
