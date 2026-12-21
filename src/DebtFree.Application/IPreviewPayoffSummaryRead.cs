namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for bounded synthetic payoff-summary previews.
/// </summary>
public interface IPreviewPayoffSummaryRead
{
    PreviewValidationResult<PreviewPayoffSummaryResult> GetPreviewPayoffSummary(
        string? scenario = null,
        bool? includeDrafts = null,
        string? referenceDate = null);
}
