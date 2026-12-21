namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving signed-out synthetic account capabilities
/// and native device/wiring disclosures without authentication side-effects.
/// </summary>
public sealed class SyntheticPreviewAccountCapabilitiesRead : IPreviewAccountCapabilitiesRead
{
    private readonly PreviewAccountConsentRead _reader = new();

    public PreviewValidationResult<PreviewAccountCapabilities> GetPreviewAccountCapabilities()
    {
        return _reader.GetAccountCapabilities();
    }
}
