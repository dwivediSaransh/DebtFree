namespace DebtFree.Application;

using System.Text.RegularExpressions;
using DebtFree.Domain;

/// <summary>
/// Read-only application port for supported preview locales and signed-out guest boundary disclosures.
/// </summary>
public interface IPreviewLocaleBoundaryRead
{
    PreviewValidationResult<PreviewSupportedLocales> GetSupportedLocales(string? locale = null);

    PreviewValidationResult<LocalizedBoundaryCopy> GetLocalizedBoundaryCopy(string? locale);

    PreviewValidationResult<string> ValidateLocale(string? locale);

    PreviewValidationResult<PreviewSignedOutBoundary> GetSignedOutBoundary();

    PreviewValidationResult<SignedOutBoundaryState> GetSignedOutBoundaryState();
}

/// <summary>
/// Pure application reader and validator for synthetic preview locales and signed-out guest boundaries.
/// </summary>
public class PreviewLocaleBoundaryRead : IPreviewLocaleBoundaryRead
{
    private const int MaxLocaleLength = 35;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex LocaleFormatRegex = new(
        @"^[A-Za-z]{2,3}(?:-[A-Za-z0-9]{2,8})*\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex ForbiddenCredentialRegex = new(
        @"\b(?:jwt_token|access_token|password|secret_key)\b|\bbearer\s+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly IReadOnlyList<Regex> ForbiddenBankBrandRegexes =
        PreviewContractConstants.ForbiddenBankBrands
            .Select(brand => new Regex(
                $@"\b{Regex.Escape(brand)}\b",
                RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                RegexTimeout))
            .ToArray();

    public static readonly PreviewLocaleOption EnglishIndiaOption = new(
        Id: PreviewLocaleBoundaryConstants.EnglishIndia.Id,
        Label: PreviewLocaleBoundaryConstants.EnglishIndia.Label,
        NativeLabel: PreviewLocaleBoundaryConstants.EnglishIndia.NativeLabel,
        IsDraftTranslation: PreviewLocaleBoundaryConstants.EnglishIndia.IsDraftTranslation,
        ReviewStatus: PreviewLocaleBoundaryConstants.EnglishIndia.ReviewStatus,
        AccessibilityLabel: PreviewLocaleBoundaryConstants.EnglishIndia.AccessibilityLabel);

    public static readonly PreviewLocaleOption HindiIndiaOption = new(
        Id: PreviewLocaleBoundaryConstants.HindiIndia.Id,
        Label: PreviewLocaleBoundaryConstants.HindiIndia.Label,
        NativeLabel: PreviewLocaleBoundaryConstants.HindiIndia.NativeLabel,
        IsDraftTranslation: PreviewLocaleBoundaryConstants.HindiIndia.IsDraftTranslation,
        ReviewStatus: PreviewLocaleBoundaryConstants.HindiIndia.ReviewStatus,
        AccessibilityLabel: PreviewLocaleBoundaryConstants.HindiIndia.AccessibilityLabel);

    public static readonly PreviewLocaleOption MarathiIndiaOption = new(
        Id: PreviewLocaleBoundaryConstants.MarathiIndia.Id,
        Label: PreviewLocaleBoundaryConstants.MarathiIndia.Label,
        NativeLabel: PreviewLocaleBoundaryConstants.MarathiIndia.NativeLabel,
        IsDraftTranslation: PreviewLocaleBoundaryConstants.MarathiIndia.IsDraftTranslation,
        ReviewStatus: PreviewLocaleBoundaryConstants.MarathiIndia.ReviewStatus,
        AccessibilityLabel: PreviewLocaleBoundaryConstants.MarathiIndia.AccessibilityLabel);

    public static readonly LocalizedBoundaryCopy EnglishBoundaryCopy = new(
        Locale: PreviewLocaleBoundaryConstants.EnglishIndia.Id,
        NonRecommendationNotice: PreviewLocaleBoundaryConstants.EnglishIndia.NonRecommendationNotice,
        SyntheticPreviewNotice: PreviewLocaleBoundaryConstants.EnglishIndia.SyntheticPreviewNotice,
        DraftTranslationDisclaimer: PreviewLocaleBoundaryConstants.EnglishIndia.DraftTranslationDisclaimer,
        LocalePilotScopeNotice: PreviewLocaleBoundaryConstants.EnglishIndia.LocalePilotScopeNotice);

    public static readonly LocalizedBoundaryCopy HindiBoundaryCopy = new(
        Locale: PreviewLocaleBoundaryConstants.HindiIndia.Id,
        NonRecommendationNotice: PreviewLocaleBoundaryConstants.HindiIndia.NonRecommendationNotice,
        SyntheticPreviewNotice: PreviewLocaleBoundaryConstants.HindiIndia.SyntheticPreviewNotice,
        DraftTranslationDisclaimer: PreviewLocaleBoundaryConstants.HindiIndia.DraftTranslationDisclaimer,
        LocalePilotScopeNotice: PreviewLocaleBoundaryConstants.HindiIndia.LocalePilotScopeNotice);

    public static readonly LocalizedBoundaryCopy MarathiBoundaryCopy = new(
        Locale: PreviewLocaleBoundaryConstants.MarathiIndia.Id,
        NonRecommendationNotice: PreviewLocaleBoundaryConstants.MarathiIndia.NonRecommendationNotice,
        SyntheticPreviewNotice: PreviewLocaleBoundaryConstants.MarathiIndia.SyntheticPreviewNotice,
        DraftTranslationDisclaimer: PreviewLocaleBoundaryConstants.MarathiIndia.DraftTranslationDisclaimer,
        LocalePilotScopeNotice: PreviewLocaleBoundaryConstants.MarathiIndia.LocalePilotScopeNotice);

    public static readonly IReadOnlyList<PreviewLocaleOption> DefaultLocaleOptions = Array.AsReadOnly(
    [
        EnglishIndiaOption,
        HindiIndiaOption,
        MarathiIndiaOption
    ]);

    public static readonly IReadOnlyList<LocalizedBoundaryCopy> DefaultLocalizedBoundaryCopy = Array.AsReadOnly(
    [
        EnglishBoundaryCopy,
        HindiBoundaryCopy,
        MarathiBoundaryCopy
    ]);

    public static readonly PreviewSupportedLocales DefaultSupportedLocales = new(
        SupportedLocales: PreviewLocaleBoundaryConstants.SupportedLocales,
        DefaultLocale: PreviewLocaleBoundaryConstants.DefaultLocale,
        LocaleOptions: DefaultLocaleOptions,
        LocalizedBoundaryCopy: DefaultLocalizedBoundaryCopy);

    public static readonly SignedOutBoundaryNotices DefaultSignedOutBoundaryNotices = new(
        LoginUnavailableMessage: PreviewLocaleBoundaryConstants.SignedOutNotices.LoginUnavailableMessage,
        AuthFlowBlockedMessage: PreviewLocaleBoundaryConstants.SignedOutNotices.AuthFlowBlockedMessage,
        StorageLimitationMessage: PreviewLocaleBoundaryConstants.SignedOutNotices.StorageLimitationMessage,
        HelpWiringNotice: PreviewLocaleBoundaryConstants.SignedOutNotices.HelpWiringNotice,
        NoCredentialStorageNotice: PreviewLocaleBoundaryConstants.SignedOutNotices.NoCredentialStorageNotice,
        ResetNotice: PreviewLocaleBoundaryConstants.SignedOutNotices.ResetNotice,
        OfflineReadyNotice: PreviewLocaleBoundaryConstants.SignedOutNotices.OfflineReadyNotice);

    public static readonly SignedOutBoundaryState DefaultSignedOutBoundaryState = new(
        IsAuthenticated: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.IsAuthenticated,
        Session: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.Session,
        Token: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.Token,
        CanSignIn: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.CanSignIn,
        AuthFlowAvailable: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.AuthFlowAvailable,
        ServiceWiringPending: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.ServiceWiringPending,
        PkceReady: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.PkceReady,
        OsSecureStoreReady: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.OsSecureStoreReady,
        OfflineCapable: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.OfflineCapable,
        StorageKind: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.StorageKind,
        PersistedGlobally: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.PersistedGlobally,
        ResetControlAvailable: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.ResetControlAvailable,
        AttemptCount: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.AttemptCount,
        ExpiryCount: PreviewLocaleBoundaryConstants.BoundaryStateDefaults.ExpiryCount);

    public static readonly PreviewSignedOutBoundary DefaultSignedOutBoundary = new(
        GuestModeActive: PreviewLocaleBoundaryConstants.DefaultGuestModeActive,
        OfflineReady: PreviewLocaleBoundaryConstants.DefaultOfflineReady,
        StorageKind: PreviewLocaleBoundaryConstants.StorageKindMemoryOnly,
        ZeroPersistence: PreviewLocaleBoundaryConstants.DefaultZeroPersistence,
        ResetControlAvailable: PreviewLocaleBoundaryConstants.DefaultResetControlAvailable,
        BoundaryNotices: DefaultSignedOutBoundaryNotices);

    public static readonly SyntheticProvenanceInfo DefaultProvenance = new(
        IsSynthetic: true,
        IsVerifiedSource: false,
        ProvenanceStatus: PreviewContractConstants.ProvenanceStatusSyntheticPreview,
        IsReadOnlyPreview: true,
        Notes: "Preview locale and boundary metadata are immutable and synthetic. No real customer locale preferences, accounts, or server-side wiring are modeled.");

    public static readonly SessionTokenSecurityPolicy DefaultSessionSecurity = new(
        Enforced: true,
        Session: null,
        Token: null,
        AllowBearerTokens: false,
        AllowSessionCookies: false,
        AllowJwtTokens: false,
        Notes: "Server never issues or recognizes session tokens, bearer authorization headers, or session cookies in preview mode.");

    public static readonly MutationSecurityPolicy DefaultMutationSecurity = new(
        Enforced: true,
        MutationsAllowed: false,
        SubscriptionsAllowed: false,
        AllowWriteTokens: false,
        CsrfSessionElevation: false,
        Notes: "Local GraphQL schema contains zero MutationType or SubscriptionType definitions. All mutation operations and state write tokens fail closed.");

    public PreviewValidationResult<PreviewSupportedLocales> GetSupportedLocales(string? locale = null)
    {
        if (locale is null)
        {
            return PreviewValidationResult<PreviewSupportedLocales>.Success(DefaultSupportedLocales);
        }

        var validation = ValidateLocale(locale);
        if (!validation.IsValid)
        {
            if (string.Equals(validation.Error!.Code, "UNKNOWN_LOCALE", StringComparison.Ordinal))
            {
                // Preserve full supportedLocales declaration while falling back boundary copy deterministically to en-IN.
                var fallback = new PreviewSupportedLocales(
                    SupportedLocales: PreviewLocaleBoundaryConstants.SupportedLocales,
                    DefaultLocale: PreviewLocaleBoundaryConstants.DefaultLocale,
                    LocaleOptions: DefaultLocaleOptions,
                    LocalizedBoundaryCopy: Array.AsReadOnly([EnglishBoundaryCopy]));

                return PreviewValidationResult<PreviewSupportedLocales>.Success(fallback);
            }

            return PreviewValidationResult<PreviewSupportedLocales>.Failure(
                validation.Error.Code,
                validation.Error.Message,
                validation.Error.Field);
        }

        var matchedCopy = DefaultLocalizedBoundaryCopy
            .First(c => string.Equals(c.Locale, validation.Value, StringComparison.Ordinal));

        var filtered = new PreviewSupportedLocales(
            SupportedLocales: PreviewLocaleBoundaryConstants.SupportedLocales,
            DefaultLocale: PreviewLocaleBoundaryConstants.DefaultLocale,
            LocaleOptions: DefaultLocaleOptions,
            LocalizedBoundaryCopy: Array.AsReadOnly([matchedCopy]));

        return PreviewValidationResult<PreviewSupportedLocales>.Success(filtered);
    }

    public PreviewValidationResult<LocalizedBoundaryCopy> GetLocalizedBoundaryCopy(string? locale)
    {
        var validation = ValidateLocale(locale);
        if (!validation.IsValid)
        {
            return PreviewValidationResult<LocalizedBoundaryCopy>.Failure(
                validation.Error!.Code,
                validation.Error.Message,
                validation.Error.Field);
        }

        var matched = DefaultLocalizedBoundaryCopy.FirstOrDefault(c =>
            string.Equals(c.Locale, validation.Value, StringComparison.Ordinal));

        if (matched is null)
        {
            return PreviewValidationResult<LocalizedBoundaryCopy>.Failure(
                "UNKNOWN_LOCALE",
                $"Locale '{locale}' is unknown. Supported locales are: {string.Join(", ", PreviewLocaleBoundaryConstants.SupportedLocales)}.",
                "locale");
        }

        return PreviewValidationResult<LocalizedBoundaryCopy>.Success(matched);
    }

    public PreviewValidationResult<string> ValidateLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_LOCALE",
                "Locale is required and cannot be null, empty, or whitespace.",
                "locale");
        }

        if (ForbiddenCredentialRegex.IsMatch(locale))
        {
            return PreviewValidationResult<string>.Failure(
                "FORBIDDEN_LOCALE_VALUE",
                "Locale query cannot contain credential or token strings.",
                "locale");
        }

        if (ForbiddenBankBrandRegexes.Any(r => r.IsMatch(locale)))
        {
            return PreviewValidationResult<string>.Failure(
                "FORBIDDEN_LOCALE_VALUE",
                "Locale query cannot contain real bank or financial institution brand names.",
                "locale");
        }

        if (locale.Length > MaxLocaleLength || !LocaleFormatRegex.IsMatch(locale))
        {
            return PreviewValidationResult<string>.Failure(
                "MALFORMED_LOCALE",
                "Locale must be a valid BCP-47-style tag up to 35 characters using ASCII letters, digits, and hyphens only.",
                "locale");
        }

        if (!PreviewLocaleBoundaryConstants.SupportedLocales.Contains(locale, StringComparer.Ordinal))
        {
            return PreviewValidationResult<string>.Failure(
                "UNKNOWN_LOCALE",
                $"Locale '{locale}' is unknown. Supported locales are: {string.Join(", ", PreviewLocaleBoundaryConstants.SupportedLocales)}.",
                "locale");
        }

        return PreviewValidationResult<string>.Success(locale);
    }

    public PreviewValidationResult<PreviewSignedOutBoundary> GetSignedOutBoundary()
    {
        return PreviewValidationResult<PreviewSignedOutBoundary>.Success(DefaultSignedOutBoundary);
    }

    public PreviewValidationResult<SignedOutBoundaryState> GetSignedOutBoundaryState()
    {
        return PreviewValidationResult<SignedOutBoundaryState>.Success(DefaultSignedOutBoundaryState);
    }
}
