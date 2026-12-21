namespace DebtFree.Domain;

public static class PreviewAccountConsentConstants
{
    public const string SessionStatusSignedOut = "signed_out";
    public const string StorageKindMemoryOnly = "memory_only";
    public const bool DefaultCanSignIn = false;
    public const bool DefaultAuthFlowAvailable = false;
    public const bool DefaultPkceReady = false;
    public const bool DefaultOsSecureStoreReady = false;
    public const bool DefaultPendingWiring = true;

    public const string CategoryAnalytics = "analytics";
    public const string CategoryMarketing = "marketing";
    public const string CategoryExternalFinance = "externalFinance";

    public static readonly IReadOnlyList<string> AllowedConsentCategories =
    [
        CategoryAnalytics,
        CategoryMarketing,
        CategoryExternalFinance
    ];

    public static class AccountBoundary
    {
        public const string PanelTitle = "Native account capabilities";
        public const string StatusLabel = "Signed out · Local synthetic preview";
        public const string SessionLabel = "No active session (session: null, token: null)";
        public const string LoginUnavailableMessage = "Real login is unavailable. Real service endpoints and device wiring are pending. No session or token was issued.";
        public const string AuthFlowBlockedMessage = "System browser authflow is unavailable: native PKCE login and server endpoints are pending human gates.";
        public const string StorageLimitationMessage = "Storage is local memory-only. No tokens or credentials can be stored in native OS secure storage.";
        public const string HelpWiringNotice = "Real service endpoints and native device wiring (ASP.NET Core OpenIddict backend and system-browser PKCE) are pending delivery gates (G0-G5).";
        public const string NoCredentialStorageNotice = "Mock credential store has no credentials and cannot issue tokens.";
    }

    public static class SessionExpiry
    {
        public const string BannerTitle = "Session expired · Signed out";
        public const string StatusLabel = "Session expired · Signed out";
        public const string ExpiryMessage = "Your preview session has expired. Sensitive preview selection has been cleared and signed-out status is restored.";
        public const string NoRevocationClaim = "Local preview only: no real logout, token revocation, or server-side session invalidation was performed. ASP.NET Core OpenIddict server and native PKCE remain pending delivery gates (G0-G5).";
        public const string StaleAsyncGuard = "Stale async data cannot reappear: in-flight loaders and cached responses have been cancelled and purged.";
        public const string HelpExpiryNotice = "Preview session expiry immediately clears sensitive fixture selection and in-memory drafts, aborts in-flight network simulation, and returns the screen to signed-out status without claiming server token revocation.";
    }

    public static class ConsentBoundary
    {
        public const string ToggleDoesNotImplyBankPermission = "Toggling optional consent does not imply bank or account permission. No external banking credentials or account authorizations are established.";
        public const string DecliningNeverBlocksBrowsing = "Declining optional consent never blocks local browsing. All preview sections and local calculators remain fully accessible.";
        public const string NoTelemetryActivated = "Local synthetic preview: no analytics, marketing, or external financial providers are activated.";
        public const string DefaultOffExplanation = "All optional preview controls default to Off. You can freely explore the preview without enabling any optional items.";
        public const string WithdrawalClearsLocalIntentOnly = "Withdrawing consent or resetting removes only app-owned fictional preview intents from local memory, without claiming backend deletion or server-side revocation.";
        public const string ActionBlockedConsentOff = "Synthetic optional action blocked: consent is Off. Navigation cannot re-enable denied consent.";
    }

    public static class AnalyticsCategory
    {
        public const string Category = CategoryAnalytics;
        public const string Label = "Analytics Preview";
        public const string Subtitle = "Allow simulated usage metrics. No telemetry or analytics providers are activated.";
        public const bool DefaultState = false;
        public const bool IsNonBlocking = true;
        public const string StorageScope = StorageKindMemoryOnly;
        public const string Notice = "Fictional analytics usage metric preview intent (local memory only)";
        public const string ActionLabel = "Queue Analytics Preview Intent";
        public const string AccessibilityLabel = "Toggle analytics preview consent";
    }

    public static class MarketingCategory
    {
        public const string Category = CategoryMarketing;
        public const string Label = "Marketing Preview";
        public const string Subtitle = "Allow simulated educational announcements. No third-party marketing services are activated.";
        public const bool DefaultState = false;
        public const bool IsNonBlocking = true;
        public const string StorageScope = StorageKindMemoryOnly;
        public const string Notice = "Fictional educational announcement preview intent (local memory only)";
        public const string ActionLabel = "Queue Marketing Preview Intent";
        public const string AccessibilityLabel = "Toggle marketing preview consent";
    }

    public static class ExternalFinanceCategory
    {
        public const string Category = CategoryExternalFinance;
        public const string Label = "External Finance Preview";
        public const string Subtitle = "Allow simulated external financial preview features. Toggling does not imply bank or account permission.";
        public const bool DefaultState = false;
        public const bool IsNonBlocking = true;
        public const string StorageScope = StorageKindMemoryOnly;
        public const string Notice = "Fictional external finance sync preview intent (local memory only)";
        public const string ActionLabel = "Queue External Finance Preview Intent";
        public const string AccessibilityLabel = "Toggle external finance preview consent";
    }

    public static readonly IReadOnlyList<string> PreservedDeliveryGates =
    [
        "G0", "G1", "G2", "G3", "G4", "G5"
    ];
}

public sealed record AccountBoundaryNotices(
    string PanelTitle,
    string StatusLabel,
    string SessionLabel,
    string LoginUnavailableMessage,
    string AuthFlowBlockedMessage,
    string StorageLimitationMessage,
    string HelpWiringNotice,
    string NoCredentialStorageNotice);

public sealed record AccountSessionExpiryNotices(
    string BannerTitle,
    string StatusLabel,
    string ExpiryMessage,
    string NoRevocationClaim,
    string StaleAsyncGuard,
    string HelpExpiryNotice);

public sealed record PreviewAccountCapabilities(
    string SessionStatus,
    bool CanSignIn,
    bool AuthFlowAvailable,
    string StorageKind,
    bool PkceReady,
    bool OsSecureStoreReady,
    bool PendingWiring,
    AccountBoundaryNotices BoundaryNotices,
    AccountSessionExpiryNotices? SessionExpiryNotices = null);

public sealed record ConsentBoundaryNotices(
    string ToggleDoesNotImplyBankPermission,
    string DecliningNeverBlocksBrowsing,
    string NoTelemetryActivated,
    string DefaultOffExplanation,
    string WithdrawalClearsLocalIntentOnly,
    string ActionBlockedConsentOff);

public sealed record ConsentCategoryDisclosure(
    string Category,
    string Label,
    string Subtitle,
    bool DefaultState,
    bool IsNonBlocking,
    string StorageScope,
    string Notice,
    string ActionLabel,
    string AccessibilityLabel);

public sealed record PreviewConsentDisclosures(
    IReadOnlyList<ConsentCategoryDisclosure> Categories,
    ConsentBoundaryNotices BoundaryNotices);

public sealed record SyntheticProvenanceInfo(
    bool IsSynthetic,
    bool IsVerifiedSource,
    string ProvenanceStatus,
    bool IsReadOnlyPreview,
    string Notes);

public sealed record SessionTokenSecurityPolicy(
    bool Enforced,
    string? Session,
    string? Token,
    bool AllowBearerTokens,
    bool AllowSessionCookies,
    bool AllowJwtTokens,
    string Notes);

public sealed record MutationSecurityPolicy(
    bool Enforced,
    bool MutationsAllowed,
    bool SubscriptionsAllowed,
    bool AllowWriteTokens,
    bool CsrfSessionElevation,
    string Notes);
