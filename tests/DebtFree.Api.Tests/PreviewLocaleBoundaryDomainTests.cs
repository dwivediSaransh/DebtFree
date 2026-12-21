namespace DebtFree.Api.Tests;

using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewLocaleBoundaryDomainTests
{
    private readonly PreviewLocaleBoundaryRead _reader = new();

    [Fact]
    public void ImmutableDefaultValues_SupportedLocales_MatchesContract()
    {
        var locales = PreviewLocaleBoundaryRead.DefaultSupportedLocales;

        Assert.Equal(["en-IN", "hi-IN", "mr-IN"], locales.SupportedLocales);
        Assert.Equal("en-IN", locales.DefaultLocale);
        Assert.Equal(3, locales.LocaleOptions.Count);
        Assert.Equal(3, locales.LocalizedBoundaryCopy.Count);

        // Ensure exposed collection properties cannot be mutated via array/list casts.
        Assert.Throws<NotSupportedException>(() => ((IList<string>)locales.SupportedLocales)[0] = "fr-FR");
        Assert.Throws<NotSupportedException>(() => ((IList<PreviewLocaleOption>)locales.LocaleOptions).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<LocalizedBoundaryCopy>)locales.LocalizedBoundaryCopy).Clear());

        var en = locales.LocaleOptions[0];
        Assert.Equal("en-IN", en.Id);
        Assert.Equal("English (en-IN)", en.Label);
        Assert.Equal("English (India)", en.NativeLabel);
        Assert.False(en.IsDraftTranslation);
        Assert.Equal("canonical-english", en.ReviewStatus);
        Assert.Equal("Switch preview locale to English (en-IN)", en.AccessibilityLabel);

        var hi = locales.LocaleOptions[1];
        Assert.Equal("hi-IN", hi.Id);
        Assert.Equal("हिन्दी · Draft (hi-IN)", hi.Label);
        Assert.Equal("हिन्दी (मसौदा)", hi.NativeLabel);
        Assert.True(hi.IsDraftTranslation);
        Assert.Equal("draft-pending-human-linguistic-and-legal-review", hi.ReviewStatus);
        Assert.Equal("Switch preview locale to Hindi draft preview (hi-IN)", hi.AccessibilityLabel);

        var mr = locales.LocaleOptions[2];
        Assert.Equal("mr-IN", mr.Id);
        Assert.Equal("मराठी · Draft (mr-IN)", mr.Label);
        Assert.Equal("मराठी (मसुदा)", mr.NativeLabel);
        Assert.True(mr.IsDraftTranslation);
        Assert.Equal("draft-pending-human-linguistic-and-legal-review", mr.ReviewStatus);
        Assert.Equal("Switch preview locale to Marathi draft preview (mr-IN)", mr.AccessibilityLabel);

        var enCopy = locales.LocalizedBoundaryCopy[0];
        Assert.Equal("en-IN", enCopy.Locale);
        Assert.Null(enCopy.DraftTranslationDisclaimer);
        Assert.Contains("No financial recommendation", enCopy.NonRecommendationNotice);
        Assert.Contains("fictional synthetic fixtures", enCopy.SyntheticPreviewNotice);

        var hiCopy = locales.LocalizedBoundaryCopy[1];
        Assert.Equal("hi-IN", hiCopy.Locale);
        Assert.NotNull(hiCopy.DraftTranslationDisclaimer);
        Assert.NotEmpty(hiCopy.NonRecommendationNotice);
        Assert.NotEmpty(hiCopy.SyntheticPreviewNotice);
        Assert.NotEmpty(hiCopy.LocalePilotScopeNotice);

        var mrCopy = locales.LocalizedBoundaryCopy[2];
        Assert.Equal("mr-IN", mrCopy.Locale);
        Assert.NotNull(mrCopy.DraftTranslationDisclaimer);
        Assert.NotEmpty(mrCopy.NonRecommendationNotice);
        Assert.NotEmpty(mrCopy.SyntheticPreviewNotice);
        Assert.NotEmpty(mrCopy.LocalePilotScopeNotice);
    }

    [Fact]
    public void TruthfulGuestModeBoundary_MatchesContractAndZeroPersistence()
    {
        var boundaryResult = _reader.GetSignedOutBoundary();
        Assert.True(boundaryResult.IsValid);
        Assert.Null(boundaryResult.Error);
        var boundary = boundaryResult.Value!;

        Assert.True(boundary.GuestModeActive);
        Assert.True(boundary.OfflineReady);
        Assert.Equal("memory_only", boundary.StorageKind);
        Assert.True(boundary.ZeroPersistence);
        Assert.True(boundary.ResetControlAvailable);

        var notices = boundary.BoundaryNotices;
        Assert.Equal(
            "Real login is unavailable. Real service endpoints and device wiring are pending. No session or token was issued.",
            notices.LoginUnavailableMessage);
        Assert.Equal(
            "System browser authflow is unavailable: native PKCE login and server endpoints are pending human gates.",
            notices.AuthFlowBlockedMessage);
        Assert.Equal(
            "Storage is local memory-only. No tokens or credentials can be stored in native OS secure storage.",
            notices.StorageLimitationMessage);
        Assert.Equal(
            "Real service endpoints and native device wiring (ASP.NET Core OpenIddict backend and system-browser PKCE) are pending delivery gates (G0-G5).",
            notices.HelpWiringNotice);
        Assert.Equal(
            "Mock credential store has no credentials and cannot issue tokens.",
            notices.NoCredentialStorageNotice);
        Assert.Equal(
            "Resetting the preview clears only local memory-only state. No server-side data, tokens, or records exist to clear.",
            notices.ResetNotice);
        Assert.Equal(
            "Local preview is available offline. No network connection is required for synthetic fixture display.",
            notices.OfflineReadyNotice);

        var stateResult = _reader.GetSignedOutBoundaryState();
        Assert.True(stateResult.IsValid);
        var state = stateResult.Value!;
        Assert.False(state.IsAuthenticated);
        Assert.Null(state.Session);
        Assert.Null(state.Token);
        Assert.False(state.CanSignIn);
        Assert.False(state.AuthFlowAvailable);
        Assert.True(state.ServiceWiringPending);
        Assert.False(state.PkceReady);
        Assert.False(state.OsSecureStoreReady);
        Assert.True(state.OfflineCapable);
        Assert.Equal("memory_only", state.StorageKind);
        Assert.False(state.PersistedGlobally);
        Assert.True(state.ResetControlAvailable);
        Assert.Equal(0, state.AttemptCount);
        Assert.Equal(0, state.ExpiryCount);
    }

    [Fact]
    public void ZeroSessionTokensMutationTokensAndCredentialPersistence_Enforced()
    {
        var sessionPolicy = PreviewLocaleBoundaryRead.DefaultSessionSecurity;
        Assert.True(sessionPolicy.Enforced);
        Assert.Null(sessionPolicy.Session);
        Assert.Null(sessionPolicy.Token);
        Assert.False(sessionPolicy.AllowBearerTokens);
        Assert.False(sessionPolicy.AllowSessionCookies);
        Assert.False(sessionPolicy.AllowJwtTokens);

        var mutationPolicy = PreviewLocaleBoundaryRead.DefaultMutationSecurity;
        Assert.True(mutationPolicy.Enforced);
        Assert.False(mutationPolicy.MutationsAllowed);
        Assert.False(mutationPolicy.SubscriptionsAllowed);
        Assert.False(mutationPolicy.AllowWriteTokens);
        Assert.False(mutationPolicy.CsrfSessionElevation);

        var provenance = PreviewLocaleBoundaryRead.DefaultProvenance;
        Assert.True(provenance.IsSynthetic);
        Assert.False(provenance.IsVerifiedSource);
        Assert.Equal("synthetic_preview", provenance.ProvenanceStatus);
        Assert.True(provenance.IsReadOnlyPreview);

        Assert.Equal(["G0", "G1", "G2", "G3", "G4", "G5"], PreviewLocaleBoundaryConstants.PreservedDeliveryGates);
    }

    [Fact]
    public void AbsenceOfForbiddenBankBrandsAndCredentialTokens_InAllLocaleAndBoundaryTexts()
    {
        var locales = PreviewLocaleBoundaryRead.DefaultSupportedLocales;
        var boundary = PreviewLocaleBoundaryRead.DefaultSignedOutBoundary;

        var allTexts = new List<string>
        {
            locales.DefaultLocale,
            boundary.StorageKind,
            boundary.BoundaryNotices.LoginUnavailableMessage,
            boundary.BoundaryNotices.AuthFlowBlockedMessage,
            boundary.BoundaryNotices.StorageLimitationMessage,
            boundary.BoundaryNotices.HelpWiringNotice,
            boundary.BoundaryNotices.NoCredentialStorageNotice,
            boundary.BoundaryNotices.ResetNotice,
            boundary.BoundaryNotices.OfflineReadyNotice
        };

        foreach (var option in locales.LocaleOptions)
        {
            allTexts.Add(option.Id);
            allTexts.Add(option.Label);
            allTexts.Add(option.NativeLabel);
            allTexts.Add(option.ReviewStatus);
            allTexts.Add(option.AccessibilityLabel);
        }

        foreach (var copy in locales.LocalizedBoundaryCopy)
        {
            allTexts.Add(copy.Locale);
            allTexts.Add(copy.NonRecommendationNotice);
            allTexts.Add(copy.SyntheticPreviewNotice);
            if (copy.DraftTranslationDisclaimer is not null)
            {
                allTexts.Add(copy.DraftTranslationDisclaimer);
            }
            allTexts.Add(copy.LocalePilotScopeNotice);
        }

        foreach (var text in allTexts)
        {
            foreach (var brand in PreviewContractConstants.ForbiddenBankBrands)
            {
                Assert.DoesNotContain(brand, text, StringComparison.OrdinalIgnoreCase);
            }

            foreach (var token in PreviewContractConstants.ForbiddenCredentialTokens)
            {
                Assert.DoesNotContain(token, text, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MalformedLocaleQueries_NullOrEmpty_ReturnsInvalidLocale(string? locale)
    {
        var copyResult = _reader.GetLocalizedBoundaryCopy(locale);
        Assert.False(copyResult.IsValid);
        Assert.Null(copyResult.Value);
        Assert.NotNull(copyResult.Error);
        Assert.Equal("INVALID_LOCALE", copyResult.Error.Code);
        Assert.Equal("locale", copyResult.Error.Field);

        var validateResult = _reader.ValidateLocale(locale);
        Assert.False(validateResult.IsValid);
        Assert.Equal("INVALID_LOCALE", validateResult.Error!.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetSupportedLocales_EmptyOrWhitespaceFilter_ReturnsInvalidLocale(string locale)
    {
        var result = _reader.GetSupportedLocales(locale);
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("INVALID_LOCALE", result.Error.Code);
        Assert.Equal("locale", result.Error.Field);
    }

    [Theory]
    [InlineData("en-IN;DROP TABLE")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("en IN")]
    [InlineData("en_IN")]
    [InlineData("en-IN/evil")]
    [InlineData("123-IN")]
    [InlineData("en-IN\n")]
    [InlineData("en-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")] // 37 chars > 35
    public void MalformedLocaleQueries_InvalidFormatOrLength_ReturnsMalformedLocale(string locale)
    {
        var copyResult = _reader.GetLocalizedBoundaryCopy(locale);
        Assert.False(copyResult.IsValid);
        Assert.Null(copyResult.Value);
        Assert.NotNull(copyResult.Error);
        Assert.Equal("MALFORMED_LOCALE", copyResult.Error.Code);
        Assert.Equal("locale", copyResult.Error.Field);

        var localesResult = _reader.GetSupportedLocales(locale);
        Assert.False(localesResult.IsValid);
        Assert.NotNull(localesResult.Error);
        Assert.Equal("MALFORMED_LOCALE", localesResult.Error.Code);
        Assert.Equal("locale", localesResult.Error.Field);
    }

    [Theory]
    [InlineData("hdfc")]
    [InlineData("sbi")]
    [InlineData("icici")]
    [InlineData("jwt_token")]
    [InlineData("access_token")]
    [InlineData("secret_key")]
    [InlineData("bearer abc")]
    public void MalformedLocaleQueries_ForbiddenBankBrandOrCredential_ReturnsForbiddenLocaleValue(string locale)
    {
        var copyResult = _reader.GetLocalizedBoundaryCopy(locale);
        Assert.False(copyResult.IsValid);
        Assert.Null(copyResult.Value);
        Assert.NotNull(copyResult.Error);
        Assert.Equal("FORBIDDEN_LOCALE_VALUE", copyResult.Error.Code);
        Assert.Equal("locale", copyResult.Error.Field);

        var localesResult = _reader.GetSupportedLocales(locale);
        Assert.False(localesResult.IsValid);
        Assert.NotNull(localesResult.Error);
        Assert.Equal("FORBIDDEN_LOCALE_VALUE", localesResult.Error.Code);
        Assert.Equal("locale", localesResult.Error.Field);
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("de-DE")]
    [InlineData("es-ES")]
    [InlineData("ta-IN")]
    [InlineData("EN-in")] // case sensitive canonical BCP-47 tag
    public void UnknownLocaleQueries_ReturnsUnknownLocaleOnCopyAndFallsBackToEnglishOnSupportedLocales(string locale)
    {
        var copyResult = _reader.GetLocalizedBoundaryCopy(locale);
        Assert.False(copyResult.IsValid);
        Assert.Null(copyResult.Value);
        Assert.NotNull(copyResult.Error);
        Assert.Equal("UNKNOWN_LOCALE", copyResult.Error.Code);
        Assert.Equal("locale", copyResult.Error.Field);
        Assert.Contains("Supported locales are", copyResult.Error.Message);

        var localesResult = _reader.GetSupportedLocales(locale);
        Assert.True(localesResult.IsValid);
        Assert.Null(localesResult.Error);
        Assert.NotNull(localesResult.Value);
        Assert.Equal(["en-IN", "hi-IN", "mr-IN"], localesResult.Value.SupportedLocales);
        Assert.Equal("en-IN", localesResult.Value.DefaultLocale);
        var fallbackCopy = Assert.Single(localesResult.Value.LocalizedBoundaryCopy);
        Assert.Equal("en-IN", fallbackCopy.Locale);
    }

    [Theory]
    [InlineData("en-IN", false)]
    [InlineData("hi-IN", true)]
    [InlineData("mr-IN", true)]
    public void ValidLocaleQueries_ReturnExactLocalizedBoundaryCopy(string locale, bool expectDraftDisclaimer)
    {
        var copyResult = _reader.GetLocalizedBoundaryCopy(locale);
        Assert.True(copyResult.IsValid);
        Assert.Null(copyResult.Error);
        Assert.NotNull(copyResult.Value);
        Assert.Equal(locale, copyResult.Value.Locale);
        if (expectDraftDisclaimer)
        {
            Assert.NotNull(copyResult.Value.DraftTranslationDisclaimer);
        }
        else
        {
            Assert.Null(copyResult.Value.DraftTranslationDisclaimer);
        }

        var localesResult = _reader.GetSupportedLocales(locale);
        Assert.True(localesResult.IsValid);
        Assert.Equal(["en-IN", "hi-IN", "mr-IN"], localesResult.Value!.SupportedLocales);
        Assert.Equal("en-IN", localesResult.Value.DefaultLocale);
        var single = Assert.Single(localesResult.Value.LocalizedBoundaryCopy);
        Assert.Equal(locale, single.Locale);
    }

    [Fact]
    public void GetSupportedLocales_NullFilter_ReturnsAllThreeLocales()
    {
        var result = _reader.GetSupportedLocales();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.NotNull(result.Value);
        Assert.Equal(["en-IN", "hi-IN", "mr-IN"], result.Value.SupportedLocales);
        Assert.Equal("en-IN", result.Value.DefaultLocale);
        Assert.Equal(3, result.Value.LocaleOptions.Count);
        Assert.Equal(3, result.Value.LocalizedBoundaryCopy.Count);
    }

    [Fact]
    public void PureInMemoryExecution_NoDiskOrDatabaseDependencies()
    {
        // Calling all reader methods requires zero environment variables, connection strings, or filesystem state.
        var reader = new PreviewLocaleBoundaryRead();
        Assert.True(reader.GetSupportedLocales().IsValid);
        Assert.True(reader.GetLocalizedBoundaryCopy("en-IN").IsValid);
        Assert.True(reader.GetSignedOutBoundary().IsValid);
        Assert.True(reader.GetSignedOutBoundaryState().IsValid);
    }

    [Fact]
    public void ContractJson_FullParityCheck()
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_LOCALES_AND_BOUNDARY_CONTRACT.json");

        Assert.True(File.Exists(contractPath), $"Contract file not found at {contractPath}");

        using var doc = JsonDocument.Parse(File.ReadAllText(contractPath));
        var root = doc.RootElement;

        var localesSection = root.GetProperty("previewSupportedLocales");
        var expectedSupported = localesSection.GetProperty("supportedLocales").EnumerateArray().Select(e => e.GetString()!).ToArray();
        var modelLocales = PreviewLocaleBoundaryRead.DefaultSupportedLocales;
        Assert.Equal(expectedSupported, modelLocales.SupportedLocales);
        Assert.Equal(localesSection.GetProperty("defaultLocale").GetString(), modelLocales.DefaultLocale);

        var contractOptions = localesSection.GetProperty("localeOptions").EnumerateArray().ToArray();
        Assert.Equal(contractOptions.Length, modelLocales.LocaleOptions.Count);
        for (var i = 0; i < contractOptions.Length; i++)
        {
            var jsonOpt = contractOptions[i];
            var csOpt = modelLocales.LocaleOptions[i];
            Assert.Equal(jsonOpt.GetProperty("id").GetString(), csOpt.Id);
            Assert.Equal(jsonOpt.GetProperty("label").GetString(), csOpt.Label);
            Assert.Equal(jsonOpt.GetProperty("nativeLabel").GetString(), csOpt.NativeLabel);
            Assert.Equal(jsonOpt.GetProperty("isDraftTranslation").GetBoolean(), csOpt.IsDraftTranslation);
            Assert.Equal(jsonOpt.GetProperty("reviewStatus").GetString(), csOpt.ReviewStatus);
            Assert.Equal(jsonOpt.GetProperty("accessibilityLabel").GetString(), csOpt.AccessibilityLabel);
        }

        var contractCopyMap = localesSection.GetProperty("localizedBoundaryCopy");
        foreach (var csCopy in modelLocales.LocalizedBoundaryCopy)
        {
            var jsonCopy = contractCopyMap.GetProperty(csCopy.Locale);
            Assert.Equal(jsonCopy.GetProperty("locale").GetString(), csCopy.Locale);
            Assert.Equal(jsonCopy.GetProperty("nonRecommendationNotice").GetString(), csCopy.NonRecommendationNotice);
            Assert.Equal(jsonCopy.GetProperty("syntheticPreviewNotice").GetString(), csCopy.SyntheticPreviewNotice);
            var jsonDisclaimer = jsonCopy.GetProperty("draftTranslationDisclaimer");
            var expectedDisclaimer = jsonDisclaimer.ValueKind == JsonValueKind.Null ? null : jsonDisclaimer.GetString();
            Assert.Equal(expectedDisclaimer, csCopy.DraftTranslationDisclaimer);
            Assert.Equal(jsonCopy.GetProperty("localePilotScopeNotice").GetString(), csCopy.LocalePilotScopeNotice);
        }

        var boundarySection = root.GetProperty("previewSignedOutBoundary");
        var modelBoundary = PreviewLocaleBoundaryRead.DefaultSignedOutBoundary;
        Assert.Equal(boundarySection.GetProperty("guestModeActive").GetBoolean(), modelBoundary.GuestModeActive);
        Assert.Equal(boundarySection.GetProperty("offlineReady").GetBoolean(), modelBoundary.OfflineReady);
        Assert.Equal(boundarySection.GetProperty("storageKind").GetString(), modelBoundary.StorageKind);
        Assert.Equal(boundarySection.GetProperty("zeroPersistence").GetBoolean(), modelBoundary.ZeroPersistence);
        Assert.Equal(boundarySection.GetProperty("resetControlAvailable").GetBoolean(), modelBoundary.ResetControlAvailable);

        var jsonNotices = boundarySection.GetProperty("boundaryNotices");
        Assert.Equal(jsonNotices.GetProperty("loginUnavailableMessage").GetString(), modelBoundary.BoundaryNotices.LoginUnavailableMessage);
        Assert.Equal(jsonNotices.GetProperty("authFlowBlockedMessage").GetString(), modelBoundary.BoundaryNotices.AuthFlowBlockedMessage);
        Assert.Equal(jsonNotices.GetProperty("storageLimitationMessage").GetString(), modelBoundary.BoundaryNotices.StorageLimitationMessage);
        Assert.Equal(jsonNotices.GetProperty("helpWiringNotice").GetString(), modelBoundary.BoundaryNotices.HelpWiringNotice);
        Assert.Equal(jsonNotices.GetProperty("noCredentialStorageNotice").GetString(), modelBoundary.BoundaryNotices.NoCredentialStorageNotice);
        Assert.Equal(jsonNotices.GetProperty("resetNotice").GetString(), modelBoundary.BoundaryNotices.ResetNotice);
        Assert.Equal(jsonNotices.GetProperty("offlineReadyNotice").GetString(), modelBoundary.BoundaryNotices.OfflineReadyNotice);

        var jsonState = boundarySection.GetProperty("boundaryState");
        var modelState = PreviewLocaleBoundaryRead.DefaultSignedOutBoundaryState;
        Assert.Equal(jsonState.GetProperty("isAuthenticated").GetBoolean(), modelState.IsAuthenticated);
        Assert.Null(modelState.Session);
        Assert.Null(modelState.Token);
        Assert.Equal(jsonState.GetProperty("canSignIn").GetBoolean(), modelState.CanSignIn);
        Assert.Equal(jsonState.GetProperty("authFlowAvailable").GetBoolean(), modelState.AuthFlowAvailable);
        Assert.Equal(jsonState.GetProperty("serviceWiringPending").GetBoolean(), modelState.ServiceWiringPending);
        Assert.Equal(jsonState.GetProperty("pkceReady").GetBoolean(), modelState.PkceReady);
        Assert.Equal(jsonState.GetProperty("osSecureStoreReady").GetBoolean(), modelState.OsSecureStoreReady);
        Assert.Equal(jsonState.GetProperty("offlineCapable").GetBoolean(), modelState.OfflineCapable);
        Assert.Equal(jsonState.GetProperty("storageKind").GetString(), modelState.StorageKind);
        Assert.Equal(jsonState.GetProperty("persistedGlobally").GetBoolean(), modelState.PersistedGlobally);
        Assert.Equal(jsonState.GetProperty("resetControlAvailable").GetBoolean(), modelState.ResetControlAvailable);
        Assert.Equal(jsonState.GetProperty("attemptCount").GetInt32(), modelState.AttemptCount);
        Assert.Equal(jsonState.GetProperty("expiryCount").GetInt32(), modelState.ExpiryCount);
    }
}
