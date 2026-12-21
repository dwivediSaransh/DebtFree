namespace DebtFree.Api.Tests;

using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewAccountConsentDomainTests
{
    private readonly PreviewAccountConsentRead _reader = new();

    [Fact]
    public void ImmutableDefaultValues_AccountCapabilities_MatchesContract()
    {
        var capabilities = PreviewAccountConsentRead.DefaultCapabilities;

        Assert.Equal("signed_out", capabilities.SessionStatus);
        Assert.False(capabilities.CanSignIn);
        Assert.False(capabilities.AuthFlowAvailable);
        Assert.Equal("memory_only", capabilities.StorageKind);
        Assert.False(capabilities.PkceReady);
        Assert.False(capabilities.OsSecureStoreReady);
        Assert.True(capabilities.PendingWiring);

        var notices = capabilities.BoundaryNotices;
        Assert.Equal("Native account capabilities", notices.PanelTitle);
        Assert.Equal("Signed out · Local synthetic preview", notices.StatusLabel);
        Assert.Equal("No active session (session: null, token: null)", notices.SessionLabel);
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

        Assert.NotNull(capabilities.SessionExpiryNotices);
        var expiry = capabilities.SessionExpiryNotices;
        Assert.Equal("Session expired · Signed out", expiry.BannerTitle);
        Assert.Equal("Session expired · Signed out", expiry.StatusLabel);
        Assert.Equal(
            "Your preview session has expired. Sensitive preview selection has been cleared and signed-out status is restored.",
            expiry.ExpiryMessage);
        Assert.Equal(
            "Local preview only: no real logout, token revocation, or server-side session invalidation was performed. ASP.NET Core OpenIddict server and native PKCE remain pending delivery gates (G0-G5).",
            expiry.NoRevocationClaim);
        Assert.Equal(
            "Stale async data cannot reappear: in-flight loaders and cached responses have been cancelled and purged.",
            expiry.StaleAsyncGuard);
        Assert.Equal(
            "Preview session expiry immediately clears sensitive fixture selection and in-memory drafts, aborts in-flight network simulation, and returns the screen to signed-out status without claiming server token revocation.",
            expiry.HelpExpiryNotice);
    }

    [Fact]
    public void ImmutableDefaultValues_ConsentDisclosures_MatchesContract()
    {
        var disclosures = PreviewAccountConsentRead.DefaultDisclosures;

        Assert.Equal(3, disclosures.Categories.Count);

        var analytics = disclosures.Categories[0];
        Assert.Equal("analytics", analytics.Category);
        Assert.Equal("Analytics Preview", analytics.Label);
        Assert.Equal("Allow simulated usage metrics. No telemetry or analytics providers are activated.", analytics.Subtitle);
        Assert.False(analytics.DefaultState);
        Assert.True(analytics.IsNonBlocking);
        Assert.Equal("memory_only", analytics.StorageScope);
        Assert.Equal("Fictional analytics usage metric preview intent (local memory only)", analytics.Notice);
        Assert.Equal("Queue Analytics Preview Intent", analytics.ActionLabel);
        Assert.Equal("Toggle analytics preview consent", analytics.AccessibilityLabel);

        var marketing = disclosures.Categories[1];
        Assert.Equal("marketing", marketing.Category);
        Assert.Equal("Marketing Preview", marketing.Label);
        Assert.Equal("Allow simulated educational announcements. No third-party marketing services are activated.", marketing.Subtitle);
        Assert.False(marketing.DefaultState);
        Assert.True(marketing.IsNonBlocking);
        Assert.Equal("memory_only", marketing.StorageScope);
        Assert.Equal("Fictional educational announcement preview intent (local memory only)", marketing.Notice);
        Assert.Equal("Queue Marketing Preview Intent", marketing.ActionLabel);
        Assert.Equal("Toggle marketing preview consent", marketing.AccessibilityLabel);

        var externalFinance = disclosures.Categories[2];
        Assert.Equal("externalFinance", externalFinance.Category);
        Assert.Equal("External Finance Preview", externalFinance.Label);
        Assert.Equal("Allow simulated external financial preview features. Toggling does not imply bank or account permission.", externalFinance.Subtitle);
        Assert.False(externalFinance.DefaultState);
        Assert.True(externalFinance.IsNonBlocking);
        Assert.Equal("memory_only", externalFinance.StorageScope);
        Assert.Equal("Fictional external finance sync preview intent (local memory only)", externalFinance.Notice);
        Assert.Equal("Queue External Finance Preview Intent", externalFinance.ActionLabel);
        Assert.Equal("Toggle external finance preview consent", externalFinance.AccessibilityLabel);

        var notices = disclosures.BoundaryNotices;
        Assert.Equal(
            "Toggling optional consent does not imply bank or account permission. No external banking credentials or account authorizations are established.",
            notices.ToggleDoesNotImplyBankPermission);
        Assert.Equal(
            "Declining optional consent never blocks local browsing. All preview sections and local calculators remain fully accessible.",
            notices.DecliningNeverBlocksBrowsing);
        Assert.Equal(
            "Local synthetic preview: no analytics, marketing, or external financial providers are activated.",
            notices.NoTelemetryActivated);
        Assert.Equal(
            "All optional preview controls default to Off. You can freely explore the preview without enabling any optional items.",
            notices.DefaultOffExplanation);
        Assert.Equal(
            "Withdrawing consent or resetting removes only app-owned fictional preview intents from local memory, without claiming backend deletion or server-side revocation.",
            notices.WithdrawalClearsLocalIntentOnly);
        Assert.Equal(
            "Synthetic optional action blocked: consent is Off. Navigation cannot re-enable denied consent.",
            notices.ActionBlockedConsentOff);
    }

    [Fact]
    public void TruthfulSignedOutState_ZeroSessionOrCredentials_Enforced()
    {
        var capabilities = PreviewAccountConsentRead.DefaultCapabilities;
        Assert.Equal("signed_out", capabilities.SessionStatus);
        Assert.False(capabilities.CanSignIn);
        Assert.False(capabilities.AuthFlowAvailable);
        Assert.Equal("memory_only", capabilities.StorageKind);
        Assert.False(capabilities.PkceReady);
        Assert.False(capabilities.OsSecureStoreReady);
        Assert.True(capabilities.PendingWiring);

        var sessionPolicy = PreviewAccountConsentRead.DefaultSessionSecurity;
        Assert.True(sessionPolicy.Enforced);
        Assert.Null(sessionPolicy.Session);
        Assert.Null(sessionPolicy.Token);
        Assert.False(sessionPolicy.AllowBearerTokens);
        Assert.False(sessionPolicy.AllowSessionCookies);
        Assert.False(sessionPolicy.AllowJwtTokens);

        var provenance = PreviewAccountConsentRead.DefaultProvenance;
        Assert.True(provenance.IsSynthetic);
        Assert.False(provenance.IsVerifiedSource);
        Assert.Equal("synthetic_preview", provenance.ProvenanceStatus);
        Assert.True(provenance.IsReadOnlyPreview);
    }

    [Fact]
    public void ZeroMutationTokens_Enforced()
    {
        var mutationPolicy = PreviewAccountConsentRead.DefaultMutationSecurity;
        Assert.True(mutationPolicy.Enforced);
        Assert.False(mutationPolicy.MutationsAllowed);
        Assert.False(mutationPolicy.SubscriptionsAllowed);
        Assert.False(mutationPolicy.AllowWriteTokens);
        Assert.False(mutationPolicy.CsrfSessionElevation);
    }

    [Fact]
    public void AbsenceOfForbiddenBankBrandsAndCredentials()
    {
        var disclosures = PreviewAccountConsentRead.DefaultDisclosures;
        var capabilities = PreviewAccountConsentRead.DefaultCapabilities;

        var allTexts = new List<string>
        {
            capabilities.SessionStatus,
            capabilities.StorageKind,
            capabilities.BoundaryNotices.PanelTitle,
            capabilities.BoundaryNotices.StatusLabel,
            capabilities.BoundaryNotices.SessionLabel,
            capabilities.BoundaryNotices.LoginUnavailableMessage,
            capabilities.BoundaryNotices.AuthFlowBlockedMessage,
            capabilities.BoundaryNotices.StorageLimitationMessage,
            capabilities.BoundaryNotices.HelpWiringNotice,
            capabilities.BoundaryNotices.NoCredentialStorageNotice,
            capabilities.SessionExpiryNotices!.BannerTitle,
            capabilities.SessionExpiryNotices.StatusLabel,
            capabilities.SessionExpiryNotices.ExpiryMessage,
            capabilities.SessionExpiryNotices.NoRevocationClaim,
            capabilities.SessionExpiryNotices.StaleAsyncGuard,
            capabilities.SessionExpiryNotices.HelpExpiryNotice,
            disclosures.BoundaryNotices.ToggleDoesNotImplyBankPermission,
            disclosures.BoundaryNotices.DecliningNeverBlocksBrowsing,
            disclosures.BoundaryNotices.NoTelemetryActivated,
            disclosures.BoundaryNotices.DefaultOffExplanation,
            disclosures.BoundaryNotices.WithdrawalClearsLocalIntentOnly,
            disclosures.BoundaryNotices.ActionBlockedConsentOff
        };

        foreach (var category in disclosures.Categories)
        {
            allTexts.Add(category.Category);
            allTexts.Add(category.Label);
            allTexts.Add(category.Subtitle);
            allTexts.Add(category.Notice);
            allTexts.Add(category.ActionLabel);
            allTexts.Add(category.AccessibilityLabel);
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
    public void MalformedCategoryQueries_NullOrEmpty_ReturnsInvalidConsentCategory(string? category)
    {
        var result = _reader.GetConsentCategory(category);
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("INVALID_CONSENT_CATEGORY", result.Error.Code);
        Assert.Equal("category", result.Error.Field);
    }

    [Theory]
    [InlineData("analytics;DROP TABLE")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("analytics evil")]
    [InlineData("external/finance")]
    [InlineData("analytics$")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")] // 65 chars
    public void MalformedCategoryQueries_InvalidCharactersOrLength_ReturnsMalformedConsentCategory(string category)
    {
        var result = _reader.GetConsentCategory(category);
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("MALFORMED_CONSENT_CATEGORY", result.Error.Code);
        Assert.Equal("category", result.Error.Field);
    }

    [Theory]
    [InlineData("hdfc")]
    [InlineData("sbi")]
    [InlineData("icici")]
    [InlineData("jwt_token")]
    [InlineData("access_token")]
    [InlineData("secret_key")]
    public void MalformedCategoryQueries_ForbiddenBankBrandOrCredential_ReturnsForbiddenCategoryValue(string category)
    {
        var result = _reader.GetConsentCategory(category);
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("FORBIDDEN_CATEGORY_VALUE", result.Error.Code);
        Assert.Equal("category", result.Error.Field);
    }

    [Theory]
    [InlineData("telemetry")]
    [InlineData("creditScore")]
    [InlineData("tracking")]
    [InlineData("biometrics")]
    [InlineData("Analytics")] // case sensitive
    [InlineData("MARKETING")] // case sensitive
    [InlineData("ExternalFinance")] // case sensitive
    public void MalformedCategoryQueries_UnknownCategory_ReturnsUnknownConsentCategory(string category)
    {
        var result = _reader.GetConsentCategory(category);
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("UNKNOWN_CONSENT_CATEGORY", result.Error.Code);
        Assert.Equal("category", result.Error.Field);
        Assert.Contains("Allowed categories are", result.Error.Message);
    }

    [Theory]
    [InlineData("analytics", "Analytics Preview")]
    [InlineData("marketing", "Marketing Preview")]
    [InlineData("externalFinance", "External Finance Preview")]
    public void ValidCategoryQueries_ReturnExactCategoryDisclosure(string category, string expectedLabel)
    {
        var result = _reader.GetConsentCategory(category);
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.NotNull(result.Value);
        Assert.Equal(category, result.Value.Category);
        Assert.Equal(expectedLabel, result.Value.Label);
        Assert.False(result.Value.DefaultState);
        Assert.True(result.Value.IsNonBlocking);
        Assert.Equal("memory_only", result.Value.StorageScope);
    }

    [Fact]
    public void GetAccountCapabilities_ReturnsSuccessWithCapabilities()
    {
        var result = _reader.GetAccountCapabilities();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.NotNull(result.Value);
        Assert.Equal("signed_out", result.Value.SessionStatus);
        Assert.False(result.Value.CanSignIn);
    }

    [Fact]
    public void GetConsentDisclosures_ReturnsSuccessWithDisclosures()
    {
        var result = _reader.GetConsentDisclosures();
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.NotNull(result.Value);
        Assert.Equal(3, result.Value.Categories.Count);
    }

    [Fact]
    public void ContractJson_FullParityCheck()
    {
        var contractPath = Path.Combine(AppContext.BaseDirectory, "contracts", "PREVIEW_ACCOUNT_AND_CONSENT_CONTRACT.json");

        Assert.True(File.Exists(contractPath), $"Contract file not found at {contractPath}");

        using var doc = JsonDocument.Parse(File.ReadAllText(contractPath));
        var root = doc.RootElement;

        var capabilitiesElement = root.GetProperty("previewAccountCapabilities");
        var capabilities = capabilitiesElement.GetProperty("capabilities");
        Assert.Equal("signed_out", capabilities.GetProperty("sessionStatus").GetProperty("value").GetString());
        Assert.False(capabilities.GetProperty("canSignIn").GetProperty("value").GetBoolean());
        Assert.False(capabilities.GetProperty("authFlowAvailable").GetProperty("value").GetBoolean());
        Assert.Equal("memory_only", capabilities.GetProperty("storageKind").GetProperty("value").GetString());
        Assert.False(capabilities.GetProperty("pkceReady").GetProperty("value").GetBoolean());
        Assert.False(capabilities.GetProperty("osSecureStoreReady").GetProperty("value").GetBoolean());
        Assert.True(capabilities.GetProperty("pendingWiring").GetProperty("value").GetBoolean());

        var disclosuresElement = root.GetProperty("previewConsentDisclosures");
        var categories = disclosuresElement.GetProperty("categories");
        Assert.Equal(3, categories.GetArrayLength());

        var expectedCategories = new[] { "analytics", "marketing", "externalFinance" };
        for (var i = 0; i < 3; i++)
        {
            var cat = categories[i];
            Assert.Equal(expectedCategories[i], cat.GetProperty("category").GetString());
            Assert.False(cat.GetProperty("defaultState").GetBoolean());
            Assert.True(cat.GetProperty("isNonBlocking").GetBoolean());
            Assert.Equal("memory_only", cat.GetProperty("storageScope").GetString());
        }
    }
}
