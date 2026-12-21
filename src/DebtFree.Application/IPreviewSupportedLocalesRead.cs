namespace DebtFree.Application;

using DebtFree.Domain;

/// <summary>
/// Read-only application port for supported synthetic preview locales and localized boundary disclosures.
/// </summary>
public interface IPreviewSupportedLocalesRead
{
    PreviewValidationResult<PreviewSupportedLocales> GetPreviewSupportedLocales(string? locale = null);
}
