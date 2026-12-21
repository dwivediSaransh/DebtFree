namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for bounded synthetic activity timeline previews.
/// </summary>
public interface IPreviewActivityRead
{
    PreviewValidationResult<PreviewActivityPage> GetPreviewActivity(
        int? limit = null,
        int? offset = null,
        string? sortOrder = null,
        string? scenario = null);
}
