namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for bounded synthetic upcoming-due previews.
/// </summary>
public interface IPreviewUpcomingDueRead
{
    PreviewValidationResult<PreviewUpcomingDueResult> GetPreviewUpcomingDue(
        int? limit = null,
        string? referenceDate = null,
        string? scenario = null);
}
