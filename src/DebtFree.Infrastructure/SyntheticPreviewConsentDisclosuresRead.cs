namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic optional consent disclosure categories
/// and boundary notices without telemetry, persistence, or provider activation.
/// </summary>
public sealed class SyntheticPreviewConsentDisclosuresRead : IPreviewConsentDisclosuresRead
{
    private readonly PreviewAccountConsentRead _reader = new();

    public PreviewValidationResult<PreviewConsentDisclosures> GetPreviewConsentDisclosures(string? category = null)
    {
        if (category is null)
        {
            return _reader.GetConsentDisclosures();
        }

        var categoryResult = _reader.GetConsentCategory(category);
        if (!categoryResult.IsValid)
        {
            var error = categoryResult.Error!;
            var safeMessage = PreviewQueryValidation.IsClientSafeErrorMessage(error.Message)
                ? error.Message
                : $"Consent category is unknown. Allowed categories are: {string.Join(", ", PreviewAccountConsentConstants.AllowedConsentCategories)}.";

            return PreviewValidationResult<PreviewConsentDisclosures>.Failure(
                error.Code,
                safeMessage,
                error.Field);
        }

        return PreviewValidationResult<PreviewConsentDisclosures>.Success(
            new PreviewConsentDisclosures(
                Categories: [categoryResult.Value!],
                BoundaryNotices: PreviewAccountConsentRead.DefaultConsentBoundaryNotices));
    }
}
