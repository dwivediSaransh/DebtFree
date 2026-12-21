namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic signed-out guest boundary
/// and offline capability disclosures without persistence, telemetry, or auth side-effects.
/// </summary>
public sealed class SyntheticPreviewSignedOutBoundaryRead : IPreviewSignedOutBoundaryRead
{
    private readonly PreviewLocaleBoundaryRead _reader = new();

    public PreviewValidationResult<PreviewSignedOutBoundary> GetPreviewSignedOutBoundary()
    {
        return _reader.GetSignedOutBoundary();
    }
}
