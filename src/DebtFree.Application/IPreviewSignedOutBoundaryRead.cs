namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for synthetic signed-out guest boundary and offline disclosures.
/// </summary>
public interface IPreviewSignedOutBoundaryRead
{
    PreviewValidationResult<PreviewSignedOutBoundary> GetPreviewSignedOutBoundary();
}
