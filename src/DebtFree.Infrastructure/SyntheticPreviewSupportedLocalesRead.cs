namespace DebtFree.Infrastructure;

using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Immutable in-memory repository serving synthetic supported preview locales
/// and localized boundary copy without persistence, auth side-effects, or external providers.
/// </summary>
public sealed class SyntheticPreviewSupportedLocalesRead : IPreviewSupportedLocalesRead
{
    private readonly PreviewLocaleBoundaryRead _reader = new();

    public PreviewValidationResult<PreviewSupportedLocales> GetPreviewSupportedLocales(string? locale = null)
    {
        var result = _reader.GetSupportedLocales(locale);
        if (result.IsValid)
        {
            return result;
        }

        var error = result.Error!;
        var safeMessage = PreviewQueryValidation.IsClientSafeErrorMessage(error.Message)
            ? error.Message
            : $"Locale filter is invalid. Supported locales are: {string.Join(", ", PreviewLocaleBoundaryConstants.SupportedLocales)}.";

        return PreviewValidationResult<PreviewSupportedLocales>.Failure(
            error.Code,
            safeMessage,
            error.Field);
    }
}
