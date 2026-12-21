namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for signed-out synthetic account capabilities and boundary disclosures.
/// </summary>
public interface IPreviewAccountCapabilitiesRead
{
    PreviewValidationResult<PreviewAccountCapabilities> GetPreviewAccountCapabilities();
}
