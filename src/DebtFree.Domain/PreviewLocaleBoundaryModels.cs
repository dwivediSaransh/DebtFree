namespace DebtFree.Domain;

/// <summary>
/// Immutable constants for the synthetic local preview locale and signed-out boundary contracts.
/// </summary>
public static class PreviewLocaleBoundaryConstants
{
    public const string LocaleEnglishIndia = "en-IN";
    public const string LocaleHindiIndia = "hi-IN";
    public const string LocaleMarathiIndia = "mr-IN";
    public const string DefaultLocale = LocaleEnglishIndia;

    public const string ReviewStatusCanonicalEnglish = "canonical-english";
    public const string ReviewStatusDraftPending = "draft-pending-human-linguistic-and-legal-review";

    public const string StorageKindMemoryOnly = PreviewAccountConsentConstants.StorageKindMemoryOnly;
    public const bool DefaultGuestModeActive = true;
    public const bool DefaultOfflineReady = true;
    public const bool DefaultZeroPersistence = true;
    public const bool DefaultResetControlAvailable = true;

    public static readonly IReadOnlyList<string> SupportedLocales = Array.AsReadOnly(
    [
        LocaleEnglishIndia,
        LocaleHindiIndia,
        LocaleMarathiIndia
    ]);

    public static readonly IReadOnlyList<string> PreservedDeliveryGates =
        PreviewAccountConsentConstants.PreservedDeliveryGates;

    public static class EnglishIndia
    {
        public const string Id = LocaleEnglishIndia;
        public const string Label = "English (en-IN)";
        public const string NativeLabel = "English (India)";
        public const bool IsDraftTranslation = false;
        public const string ReviewStatus = ReviewStatusCanonicalEnglish;
        public const string AccessibilityLabel = "Switch preview locale to English (en-IN)";
        public const string NonRecommendationNotice = "This preview is for local offline evaluation only. No financial recommendation, debt elimination promise, or advisory is implied.";
        public const string SyntheticPreviewNotice = "All figures, accounts, and debt entries shown are fictional synthetic fixtures. No real financial data, bank accounts, or transactions are displayed.";
        public const string? DraftTranslationDisclaimer = null;
        public const string LocalePilotScopeNotice = "English (en-IN) is the canonical review locale for the Maharashtra pilot synthetic preview scope.";
    }

    public static class HindiIndia
    {
        public const string Id = LocaleHindiIndia;
        public const string Label = "हिन्दी · Draft (hi-IN)";
        public const string NativeLabel = "हिन्दी (मसौदा)";
        public const bool IsDraftTranslation = true;
        public const string ReviewStatus = ReviewStatusDraftPending;
        public const string AccessibilityLabel = "Switch preview locale to Hindi draft preview (hi-IN)";
        public const string NonRecommendationNotice = "यह पूर्वावलोकन केवल स्थानीय ऑफ़लाइन मूल्यांकन के लिए है। कोई वित्तीय सलाह, कर्ज़ समाप्ति का वादा, या सलाहकारी संकेत नहीं है।";
        public const string SyntheticPreviewNotice = "दिखाई गई सभी संख्याएँ, खाते और ऋण प्रविष्टियाँ काल्पनिक सिंथेटिक फ़िक्स्चर हैं। कोई वास्तविक वित्तीय डेटा, बैंक खाते या लेनदेन प्रदर्शित नहीं किए गए हैं।";
        public const string DraftTranslationDisclaimer = "यह अनुवाद मसौदा है और मानव भाषाई एवं कानूनी समीक्षा की प्रतीक्षा में है। लाइव उत्पाद रिलीज़ के लिए अनुमोदित नहीं।";
        public const string LocalePilotScopeNotice = "हिन्दी (hi-IN) मसौदा पूर्वावलोकन — महाराष्ट्र पायलट सिंथेटिक पूर्वावलोकन के लिए समीक्षाधीन।";
    }

    public static class MarathiIndia
    {
        public const string Id = LocaleMarathiIndia;
        public const string Label = "मराठी · Draft (mr-IN)";
        public const string NativeLabel = "मराठी (मसुदा)";
        public const bool IsDraftTranslation = true;
        public const string ReviewStatus = ReviewStatusDraftPending;
        public const string AccessibilityLabel = "Switch preview locale to Marathi draft preview (mr-IN)";
        public const string NonRecommendationNotice = "हे पूर्वावलोकन केवळ स्थानिक ऑफलाइन मूल्यांकनासाठी आहे. कोणताही आर्थिक सल्ला, कर्ज निर्मूलनाचे आश्वासन किंवा सल्लागार सूचना नाही.";
        public const string SyntheticPreviewNotice = "दाखवलेले सर्व आकडे, खाती आणि कर्ज नोंदी काल्पनिक सिंथेटिक फिक्स्चर आहेत. कोणताही वास्तविक आर्थिक डेटा, बँक खाती किंवा व्यवहार दाखवले जात नाहीत.";
        public const string DraftTranslationDisclaimer = "हे भाषांतर मसुदा आहे आणि मानवी भाषिक व कायदेशीर पुनरावलोकनाच्या प्रतीक्षेत आहे. थेट उत्पादन प्रकाशनासाठी मंजूर नाही.";
        public const string LocalePilotScopeNotice = "मराठी (mr-IN) मसुदा पूर्वावलोकन — महाराष्ट्र पायलट सिंथेटिक पूर्वावलोकनासाठी पुनरावलोकनाधीन.";
    }

    public static class SignedOutNotices
    {
        public const string LoginUnavailableMessage = PreviewAccountConsentConstants.AccountBoundary.LoginUnavailableMessage;
        public const string AuthFlowBlockedMessage = PreviewAccountConsentConstants.AccountBoundary.AuthFlowBlockedMessage;
        public const string StorageLimitationMessage = PreviewAccountConsentConstants.AccountBoundary.StorageLimitationMessage;
        public const string HelpWiringNotice = PreviewAccountConsentConstants.AccountBoundary.HelpWiringNotice;
        public const string NoCredentialStorageNotice = PreviewAccountConsentConstants.AccountBoundary.NoCredentialStorageNotice;
        public const string ResetNotice = "Resetting the preview clears only local memory-only state. No server-side data, tokens, or records exist to clear.";
        public const string OfflineReadyNotice = "Local preview is available offline. No network connection is required for synthetic fixture display.";
    }

    public static class BoundaryStateDefaults
    {
        public const bool IsAuthenticated = false;
        public const string? Session = null;
        public const string? Token = null;
        public const bool CanSignIn = false;
        public const bool AuthFlowAvailable = false;
        public const bool ServiceWiringPending = true;
        public const bool PkceReady = false;
        public const bool OsSecureStoreReady = false;
        public const bool OfflineCapable = true;
        public const string StorageKind = StorageKindMemoryOnly;
        public const bool PersistedGlobally = false;
        public const bool ResetControlAvailable = true;
        public const int AttemptCount = 0;
        public const int ExpiryCount = 0;
    }
}

/// <summary>
/// Metadata describing a supported preview locale option and its draft review status.
/// </summary>
public sealed record PreviewLocaleOption(
    string Id,
    string Label,
    string NativeLabel,
    bool IsDraftTranslation,
    string ReviewStatus,
    string AccessibilityLabel);

/// <summary>
/// Localized non-recommendation and synthetic preview boundary disclosures for a locale.
/// </summary>
public sealed record LocalizedBoundaryCopy(
    string Locale,
    string NonRecommendationNotice,
    string SyntheticPreviewNotice,
    string? DraftTranslationDisclaimer,
    string LocalePilotScopeNotice);

/// <summary>
/// Read-only payload describing supported preview locales, default locale, and localized boundary copy.
/// </summary>
public sealed record PreviewSupportedLocales(
    IReadOnlyList<string> SupportedLocales,
    string DefaultLocale,
    IReadOnlyList<PreviewLocaleOption> LocaleOptions,
    IReadOnlyList<LocalizedBoundaryCopy> LocalizedBoundaryCopy);

/// <summary>
/// Truthful boundary notices explaining signed-out guest mode and zero-persistence guarantees.
/// </summary>
public sealed record SignedOutBoundaryNotices(
    string LoginUnavailableMessage,
    string AuthFlowBlockedMessage,
    string StorageLimitationMessage,
    string HelpWiringNotice,
    string NoCredentialStorageNotice,
    string ResetNotice,
    string OfflineReadyNotice);

/// <summary>
/// Underlying immutable signed-out boundary state invariant matching the mobile boundary contract.
/// </summary>
public sealed record SignedOutBoundaryState(
    bool IsAuthenticated,
    string? Session,
    string? Token,
    bool CanSignIn,
    bool AuthFlowAvailable,
    bool ServiceWiringPending,
    bool PkceReady,
    bool OsSecureStoreReady,
    bool OfflineCapable,
    string StorageKind,
    bool PersistedGlobally,
    bool ResetControlAvailable,
    int AttemptCount,
    int ExpiryCount);

/// <summary>
/// Read-only signed-out guest boundary disclosure for local synthetic preview.
/// </summary>
public sealed record PreviewSignedOutBoundary(
    bool GuestModeActive,
    bool OfflineReady,
    string StorageKind,
    bool ZeroPersistence,
    bool ResetControlAvailable,
    SignedOutBoundaryNotices BoundaryNotices);
