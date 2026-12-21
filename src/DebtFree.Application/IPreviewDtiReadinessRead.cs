namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for synthetic debt-to-income (DTI) ratio readiness previews.
/// </summary>
public interface IPreviewDtiReadinessRead
{
    PreviewValidationResult<PreviewDtiReadinessResult> GetPreviewDtiReadiness(
        string? scenario = null,
        string? monthlyIncomePaise = null,
        string? monthlyObligationsPaise = null);
}
