namespace DebtFree.Application;

using System.Text.RegularExpressions;
using DebtFree.Domain;

/// <summary>
/// Read-only application port for synthetic account capabilities and consent disclosures.
/// </summary>
public interface IPreviewAccountConsentRead
{
    PreviewValidationResult<PreviewAccountCapabilities> GetAccountCapabilities();

    PreviewValidationResult<PreviewConsentDisclosures> GetConsentDisclosures();

    PreviewValidationResult<ConsentCategoryDisclosure> GetConsentCategory(string? category);

    PreviewValidationResult<string> ValidateConsentCategory(string? category);
}

/// <summary>
/// Application reader implementing pure projection and category validation for preview account capabilities and consent disclosures.
/// </summary>
public class PreviewAccountConsentRead : IPreviewAccountConsentRead
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex CategoryFormatRegex = new(
        "^[A-Za-z0-9_-]{1,64}$",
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

    public static readonly AccountBoundaryNotices DefaultAccountBoundaryNotices = new(
        PanelTitle: PreviewAccountConsentConstants.AccountBoundary.PanelTitle,
        StatusLabel: PreviewAccountConsentConstants.AccountBoundary.StatusLabel,
        SessionLabel: PreviewAccountConsentConstants.AccountBoundary.SessionLabel,
        LoginUnavailableMessage: PreviewAccountConsentConstants.AccountBoundary.LoginUnavailableMessage,
        AuthFlowBlockedMessage: PreviewAccountConsentConstants.AccountBoundary.AuthFlowBlockedMessage,
        StorageLimitationMessage: PreviewAccountConsentConstants.AccountBoundary.StorageLimitationMessage,
        HelpWiringNotice: PreviewAccountConsentConstants.AccountBoundary.HelpWiringNotice,
        NoCredentialStorageNotice: PreviewAccountConsentConstants.AccountBoundary.NoCredentialStorageNotice);

    public static readonly AccountSessionExpiryNotices DefaultSessionExpiryNotices = new(
        BannerTitle: PreviewAccountConsentConstants.SessionExpiry.BannerTitle,
        StatusLabel: PreviewAccountConsentConstants.SessionExpiry.StatusLabel,
        ExpiryMessage: PreviewAccountConsentConstants.SessionExpiry.ExpiryMessage,
        NoRevocationClaim: PreviewAccountConsentConstants.SessionExpiry.NoRevocationClaim,
        StaleAsyncGuard: PreviewAccountConsentConstants.SessionExpiry.StaleAsyncGuard,
        HelpExpiryNotice: PreviewAccountConsentConstants.SessionExpiry.HelpExpiryNotice);

    public static readonly PreviewAccountCapabilities DefaultCapabilities = new(
        SessionStatus: PreviewAccountConsentConstants.SessionStatusSignedOut,
        CanSignIn: PreviewAccountConsentConstants.DefaultCanSignIn,
        AuthFlowAvailable: PreviewAccountConsentConstants.DefaultAuthFlowAvailable,
        StorageKind: PreviewAccountConsentConstants.StorageKindMemoryOnly,
        PkceReady: PreviewAccountConsentConstants.DefaultPkceReady,
        OsSecureStoreReady: PreviewAccountConsentConstants.DefaultOsSecureStoreReady,
        PendingWiring: PreviewAccountConsentConstants.DefaultPendingWiring,
        BoundaryNotices: DefaultAccountBoundaryNotices,
        SessionExpiryNotices: DefaultSessionExpiryNotices);

    public static readonly ConsentCategoryDisclosure AnalyticsDisclosure = new(
        Category: PreviewAccountConsentConstants.AnalyticsCategory.Category,
        Label: PreviewAccountConsentConstants.AnalyticsCategory.Label,
        Subtitle: PreviewAccountConsentConstants.AnalyticsCategory.Subtitle,
        DefaultState: PreviewAccountConsentConstants.AnalyticsCategory.DefaultState,
        IsNonBlocking: PreviewAccountConsentConstants.AnalyticsCategory.IsNonBlocking,
        StorageScope: PreviewAccountConsentConstants.AnalyticsCategory.StorageScope,
        Notice: PreviewAccountConsentConstants.AnalyticsCategory.Notice,
        ActionLabel: PreviewAccountConsentConstants.AnalyticsCategory.ActionLabel,
        AccessibilityLabel: PreviewAccountConsentConstants.AnalyticsCategory.AccessibilityLabel);

    public static readonly ConsentCategoryDisclosure MarketingDisclosure = new(
        Category: PreviewAccountConsentConstants.MarketingCategory.Category,
        Label: PreviewAccountConsentConstants.MarketingCategory.Label,
        Subtitle: PreviewAccountConsentConstants.MarketingCategory.Subtitle,
        DefaultState: PreviewAccountConsentConstants.MarketingCategory.DefaultState,
        IsNonBlocking: PreviewAccountConsentConstants.MarketingCategory.IsNonBlocking,
        StorageScope: PreviewAccountConsentConstants.MarketingCategory.StorageScope,
        Notice: PreviewAccountConsentConstants.MarketingCategory.Notice,
        ActionLabel: PreviewAccountConsentConstants.MarketingCategory.ActionLabel,
        AccessibilityLabel: PreviewAccountConsentConstants.MarketingCategory.AccessibilityLabel);

    public static readonly ConsentCategoryDisclosure ExternalFinanceDisclosure = new(
        Category: PreviewAccountConsentConstants.ExternalFinanceCategory.Category,
        Label: PreviewAccountConsentConstants.ExternalFinanceCategory.Label,
        Subtitle: PreviewAccountConsentConstants.ExternalFinanceCategory.Subtitle,
        DefaultState: PreviewAccountConsentConstants.ExternalFinanceCategory.DefaultState,
        IsNonBlocking: PreviewAccountConsentConstants.ExternalFinanceCategory.IsNonBlocking,
        StorageScope: PreviewAccountConsentConstants.ExternalFinanceCategory.StorageScope,
        Notice: PreviewAccountConsentConstants.ExternalFinanceCategory.Notice,
        ActionLabel: PreviewAccountConsentConstants.ExternalFinanceCategory.ActionLabel,
        AccessibilityLabel: PreviewAccountConsentConstants.ExternalFinanceCategory.AccessibilityLabel);

    public static readonly ConsentBoundaryNotices DefaultConsentBoundaryNotices = new(
        ToggleDoesNotImplyBankPermission: PreviewAccountConsentConstants.ConsentBoundary.ToggleDoesNotImplyBankPermission,
        DecliningNeverBlocksBrowsing: PreviewAccountConsentConstants.ConsentBoundary.DecliningNeverBlocksBrowsing,
        NoTelemetryActivated: PreviewAccountConsentConstants.ConsentBoundary.NoTelemetryActivated,
        DefaultOffExplanation: PreviewAccountConsentConstants.ConsentBoundary.DefaultOffExplanation,
        WithdrawalClearsLocalIntentOnly: PreviewAccountConsentConstants.ConsentBoundary.WithdrawalClearsLocalIntentOnly,
        ActionBlockedConsentOff: PreviewAccountConsentConstants.ConsentBoundary.ActionBlockedConsentOff);

    public static readonly PreviewConsentDisclosures DefaultDisclosures = new(
        Categories: [AnalyticsDisclosure, MarketingDisclosure, ExternalFinanceDisclosure],
        BoundaryNotices: DefaultConsentBoundaryNotices);

    public static readonly SyntheticProvenanceInfo DefaultProvenance = new(
        IsSynthetic: true,
        IsVerifiedSource: false,
        ProvenanceStatus: PreviewContractConstants.ProvenanceStatusSyntheticPreview,
        IsReadOnlyPreview: true,
        Notes: "Preview account and consent metadata are immutable and synthetic. No real customer identities, accounts, or consents are modeled.");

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

    public PreviewValidationResult<PreviewAccountCapabilities> GetAccountCapabilities()
    {
        return PreviewValidationResult<PreviewAccountCapabilities>.Success(DefaultCapabilities);
    }

    public PreviewValidationResult<PreviewConsentDisclosures> GetConsentDisclosures()
    {
        return PreviewValidationResult<PreviewConsentDisclosures>.Success(DefaultDisclosures);
    }

    public PreviewValidationResult<ConsentCategoryDisclosure> GetConsentCategory(string? category)
    {
        var validation = ValidateConsentCategory(category);
        if (!validation.IsValid)
        {
            return PreviewValidationResult<ConsentCategoryDisclosure>.Failure(
                validation.Error!.Code,
                validation.Error.Message,
                validation.Error.Field);
        }

        var matched = DefaultDisclosures.Categories.FirstOrDefault(c =>
            string.Equals(c.Category, validation.Value, StringComparison.Ordinal));

        if (matched is null)
        {
            return PreviewValidationResult<ConsentCategoryDisclosure>.Failure(
                "UNKNOWN_CONSENT_CATEGORY",
                $"Consent category '{category}' is unknown. Allowed categories are: {string.Join(", ", PreviewAccountConsentConstants.AllowedConsentCategories)}.",
                "category");
        }

        return PreviewValidationResult<ConsentCategoryDisclosure>.Success(matched);
    }

    public PreviewValidationResult<string> ValidateConsentCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_CONSENT_CATEGORY",
                "Consent category is required and cannot be null, empty, or whitespace.",
                "category");
        }

        if (category.Length > 64 || !CategoryFormatRegex.IsMatch(category))
        {
            return PreviewValidationResult<string>.Failure(
                "MALFORMED_CONSENT_CATEGORY",
                "Consent category must be an alphanumeric identifier up to 64 characters without special symbols or whitespace.",
                "category");
        }

        if (ForbiddenCredentialRegex.IsMatch(category))
        {
            return PreviewValidationResult<string>.Failure(
                "FORBIDDEN_CATEGORY_VALUE",
                "Consent category cannot contain credential or token strings.",
                "category");
        }

        if (ForbiddenBankBrandRegexes.Any(r => r.IsMatch(category)))
        {
            return PreviewValidationResult<string>.Failure(
                "FORBIDDEN_CATEGORY_VALUE",
                "Consent category cannot contain real bank or financial institution brand names.",
                "category");
        }

        if (!PreviewAccountConsentConstants.AllowedConsentCategories.Contains(category, StringComparer.Ordinal))
        {
            return PreviewValidationResult<string>.Failure(
                "UNKNOWN_CONSENT_CATEGORY",
                $"Consent category '{category}' is unknown. Allowed categories are: {string.Join(", ", PreviewAccountConsentConstants.AllowedConsentCategories)}.",
                "category");
        }

        return PreviewValidationResult<string>.Success(category);
    }
}
