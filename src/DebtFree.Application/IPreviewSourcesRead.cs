namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for bounded synthetic source previews and provenance.
/// </summary>
public interface IPreviewSourcesRead
{
    PreviewValidationResult<PreviewSourcePage> GetPreviewSources(int? limit = null, int? offset = null);

    PreviewValidationResult<PreviewSourceDetail?> GetPreviewSourceById(string id);
}
