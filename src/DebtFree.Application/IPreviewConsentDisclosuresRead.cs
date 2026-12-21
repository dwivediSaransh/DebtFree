namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for synthetic optional consent disclosure categories and boundary notices.
/// </summary>
public interface IPreviewConsentDisclosuresRead
{
    PreviewValidationResult<PreviewConsentDisclosures> GetPreviewConsentDisclosures(string? category = null);
}
