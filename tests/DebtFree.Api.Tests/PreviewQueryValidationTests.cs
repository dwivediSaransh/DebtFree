using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewQueryValidationTests
{
    private static void AssertClientSafeError<T>(
        PreviewValidationResult<T> result,
        string expectedCode,
        string expectedField,
        string? sensitiveInputNotEchoed = null)
    {
        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
        Assert.Equal(expectedCode, result.Error!.Code);
        Assert.Equal(expectedField, result.Error.Field);
        Assert.True(PreviewQueryValidation.IsClientSafeErrorMessage(result.Error.Message));
        if (!string.IsNullOrEmpty(sensitiveInputNotEchoed))
        {
            Assert.DoesNotContain(sensitiveInputNotEchoed, result.Error.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("9007199254740993")]
    [InlineData("999999999999999999")]
    public void ValidatePaise_AcceptsValidNonNegativeIntegerStrings(string paise)
    {
        var result = PreviewQueryValidation.ValidatePaise(paise);
        Assert.True(result.IsValid);
        Assert.Equal(paise, result.Value);
    }

    [Fact]
    public void ValidatePaise_PreservesNullAsNull_NeverZero()
    {
        var allowed = PreviewQueryValidation.ValidatePaise(null, allowNull: true);
        Assert.True(allowed.IsValid);
        Assert.Null(allowed.Value);

        var disallowed = PreviewQueryValidation.ValidatePaise(null, allowNull: false);
        AssertClientSafeError(disallowed, "INVALID_PAISE_AMOUNT", "amountPaise");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-1")]
    [InlineData("01")]
    [InlineData("00")]
    [InlineData("100.50")]
    [InlineData(" 100 ")]
    [InlineData("1000000000000000000")]
    [InlineData("123abc")]
    [InlineData("\u0661\u0662")]
    public void ValidatePaise_RejectsInvalidOrOutOfRangeStrings(string invalid)
    {
        var result = PreviewQueryValidation.ValidatePaise(invalid);
        AssertClientSafeError(result, "INVALID_PAISE_AMOUNT", "amountPaise");
        Assert.Null(PreviewQueryValidation.NormalizeOptionalPaiseOrNull(invalid));
    }

    [Fact]
    public void ValidateOverview_EnforcesFoundationSchemaInvariants()
    {
        var unavailable = PreviewQueryValidation.ValidateOverview(new Overview("INR", null, null, "unavailable"), previewOnly: true);
        Assert.True(unavailable.IsValid);

        var manual = PreviewQueryValidation.ValidateOverview(new Overview("INR", "2200000", DateTimeOffset.UnixEpoch, "manual"), previewOnly: true);
        Assert.True(manual.IsValid);

        var verifiedFull = PreviewQueryValidation.ValidateOverview(new Overview("INR", "2200000", DateTimeOffset.UnixEpoch, "verified_source"), previewOnly: false);
        Assert.True(verifiedFull.IsValid);

        AssertClientSafeError(
            PreviewQueryValidation.ValidateOverview(new Overview("USD", null, null, "unavailable")),
            "INVALID_CURRENCY",
            "currency");

        AssertClientSafeError(
            PreviewQueryValidation.ValidateOverview(new Overview("INR", "0", null, "unavailable")),
            "INVALID_OVERVIEW_STATE",
            "totalOutstandingPaise");

        AssertClientSafeError(
            PreviewQueryValidation.ValidateOverview(new Overview("INR", "100", null, "verified_source"), previewOnly: false),
            "INVALID_OVERVIEW_STATE",
            "overview");

        AssertClientSafeError(
            PreviewQueryValidation.ValidateOverview(new Overview("INR", "100", DateTimeOffset.UnixEpoch, "verified_source"), previewOnly: true),
            "INVALID_OVERVIEW_SOURCE",
            "source");

        AssertClientSafeError(
            PreviewQueryValidation.ValidateOverview(null),
            "INVALID_OVERVIEW",
            "overview");
    }

    [Theory]
    [InlineData(null, null, 20, 0)]
    [InlineData(1, 0, 1, 0)]
    [InlineData(50, 1000, 50, 1000)]
    public void ValidatePagination_AcceptsDefaultsAndBounds(
        int? limit,
        int? offset,
        int expectedLimit,
        int expectedOffset)
    {
        var result = PreviewQueryValidation.ValidatePagination(limit, offset);
        Assert.True(result.IsValid);
        Assert.Equal(expectedLimit, result.Value!.Limit);
        Assert.Equal(expectedOffset, result.Value.Offset);
    }

    [Theory]
    [InlineData(0, 0, "INVALID_LIMIT", "limit")]
    [InlineData(-5, 0, "INVALID_LIMIT", "limit")]
    [InlineData(51, 0, "INVALID_LIMIT", "limit")]
    [InlineData(20, -1, "INVALID_OFFSET", "offset")]
    [InlineData(20, 1001, "INVALID_OFFSET", "offset")]
    public void ValidatePagination_FailsClosedOutOfRange_WithoutClamping(
        int? limit,
        int? offset,
        string expectedCode,
        string expectedField)
    {
        var result = PreviewQueryValidation.ValidatePagination(limit, offset);
        AssertClientSafeError(result, expectedCode, expectedField);
    }

    [Theory]
    [InlineData(null, "newest_first")]
    [InlineData("newest_first", "newest_first")]
    [InlineData("oldest_first", "oldest_first")]
    public void ValidateSortOrder_AcceptsAllowedValues(string? input, string expected)
    {
        var result = PreviewQueryValidation.ValidateSortOrder(input);
        Assert.True(result.IsValid);
        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("NEWEST_FIRST")]
    [InlineData("amount_desc")]
    public void ValidateSortOrder_RejectsInvalidValues(string invalid)
    {
        var result = PreviewQueryValidation.ValidateSortOrder(invalid);
        AssertClientSafeError(result, "INVALID_SORT_ORDER", "sortOrder");
    }

    [Fact]
    public void SortActivityItems_PlacesNullTimestampsLast_AndPreservesTieOrder()
    {
        PreviewActivityItem MakeItem(string id, DateTimeOffset? ts) => new(
            id,
            $"sample-ref:{id}",
            "Sample",
            "draft_updated",
            "Sample · Local draft preview edited",
            $"Sample · {id}",
            "Detail",
            ts,
            ts is null ? "Not available" : ts.Value.ToString("O"),
            ts is null,
            ts is null ? "Unknown" : "Sample fixture timestamp",
            "INR",
            null,
            "Not available",
            true,
            "Sample provenance",
            "Read-only preview",
            "Summary",
            true,
            true);

        var t1 = new DateTimeOffset(2026, 10, 12, 9, 15, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 10, 15, 11, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 10, 18, 14, 30, 0, TimeSpan.Zero);

        var items = new[]
        {
            MakeItem("null-first", null),
            MakeItem("t2-a", t2),
            MakeItem("t1", t1),
            MakeItem("null-second", null),
            MakeItem("t3", t3),
            MakeItem("t2-b", t2)
        };

        var newest = PreviewQueryValidation.SortActivityItems(items, "newest_first");
        Assert.True(newest.IsValid);
        Assert.Equal(["t3", "t2-a", "t2-b", "t1", "null-first", "null-second"], newest.Value!.Select(x => x.Id));

        var oldest = PreviewQueryValidation.SortActivityItems(items, "oldest_first");
        Assert.True(oldest.IsValid);
        Assert.Equal(["t1", "t2-a", "t2-b", "t3", "null-first", "null-second"], oldest.Value!.Select(x => x.Id));

        var invalidSort = PreviewQueryValidation.SortActivityItems(items, "invalid");
        AssertClientSafeError(invalidSort, "INVALID_SORT_ORDER", "sortOrder");
    }

    [Theory]
    [InlineData(null, "2026-11-18")]
    [InlineData("1900-01-01", "1900-01-01")]
    [InlineData("2024-02-29", "2024-02-29")]
    [InlineData("2100-12-31", "2100-12-31")]
    public void ValidateReferenceDate_AcceptsSafeIsoCalendarDates(string? input, string expected)
    {
        var result = PreviewQueryValidation.ValidateReferenceDate(input);
        Assert.True(result.IsValid);
        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2026-02-30")]
    [InlineData("2026-02-29")]
    [InlineData("2026-13-45")]
    [InlineData("2026/10/01")]
    [InlineData("1899-12-31")]
    [InlineData("2101-01-01")]
    [InlineData("2026-11-18T00:00:00Z")]
    public void ValidateReferenceDate_RejectsInvalidCalendarDatesAndFormats(string invalid)
    {
        var result = PreviewQueryValidation.ValidateReferenceDate(invalid);
        AssertClientSafeError(result, "INVALID_REFERENCE_DATE", "referenceDate", invalid);
        Assert.Null(PreviewQueryValidation.NormalizeCalendarDateOrNull(invalid));
    }

    [Fact]
    public void TryParseSafeFixtureTimestamp_ParsesValidAndReturnsNullOnInvalidOrMissing()
    {
        var dateOnly = PreviewQueryValidation.TryParseSafeFixtureTimestamp("2026-10-15");
        Assert.Equal(new DateTimeOffset(2026, 10, 15, 0, 0, 0, TimeSpan.Zero), dateOnly);

        var ist = PreviewQueryValidation.TryParseSafeFixtureTimestamp("2026-10-15T11:00:00.250+05:30");
        Assert.NotNull(ist);
        Assert.Equal(TimeSpan.FromHours(5) + TimeSpan.FromMinutes(30), ist!.Value.Offset);
        Assert.Equal(250, ist.Value.Millisecond);

        Assert.Null(PreviewQueryValidation.TryParseSafeFixtureTimestamp(null));
        Assert.Null(PreviewQueryValidation.TryParseSafeFixtureTimestamp("   "));
        Assert.Null(PreviewQueryValidation.TryParseSafeFixtureTimestamp("2026-02-30T10:00:00.000Z"));
        Assert.Null(PreviewQueryValidation.TryParseSafeFixtureTimestamp("2026-10-15T24:00:00Z"));
        Assert.Null(PreviewQueryValidation.TryParseSafeFixtureTimestamp("2026-10-15T10:00:00+15:00"));
    }

    [Theory]
    [InlineData("fixture-housing-loan")]
    [InlineData("sample_1")]
    [InlineData("a")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void ValidateIdentifier_AcceptsSafeBoundedIdentifiers(string id)
    {
        var result = PreviewQueryValidation.ValidateIdentifier(id);
        Assert.True(result.IsValid);
        Assert.Equal(id, result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" fixture-housing-loan ")]
    [InlineData("fixture$invalid")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("user@example.com")]
    [InlineData("9876543210")]
    [InlineData("ABCDE1234F")]
    [InlineData("acct_1234")]
    [InlineData("account-99")]
    [InlineData("PAN_test")]
    [InlineData("aadhaar-sample")]
    [InlineData("token_abc")]
    [InlineData("secret-xyz")]
    [InlineData("phone_91")]
    [InlineData("email-test")]
    [InlineData("upi_handle")]
    public void ValidateIdentifier_RejectsMalformedOversizedAndPrivateIdentifiers(string? invalid)
    {
        var result = PreviewQueryValidation.ValidateIdentifier(invalid);
        AssertClientSafeError(result, "INVALID_IDENTIFIER", "id", invalid);
    }

    [Fact]
    public void ValidateProviderNeutrality_RejectsBankBrandsAndCredentialTokens()
    {
        var neutral = PreviewQueryValidation.ValidateProviderNeutrality("Simulated Housing Loan (Fixture)");
        Assert.True(neutral.IsValid);

        foreach (var forbidden in new[]
        {
            "HDFC Housing Loan",
            "State Bank of India account",
            "SBI preview",
            "ICICI sample",
            "Axis Bank statement",
            "Citibank card",
            "HSBC loan",
            "jwt_token=abc",
            "bearer secretvalue",
            "password field"
        })
        {
            Assert.False(PreviewQueryValidation.IsProviderNeutral(forbidden));
            var result = PreviewQueryValidation.ValidateProviderNeutrality(forbidden);
            AssertClientSafeError(result, "FORBIDDEN_PROVIDER_OR_CREDENTIAL_TERM", "text", forbidden);
        }
    }

    [Fact]
    public void ValidatePreviewProvenance_EnforcesSyntheticAndNotBankVerifiedInvariants()
    {
        var valid = PreviewQueryValidation.ValidatePreviewProvenance(
            isSynthetic: true,
            isVerifiedSource: false,
            verificationStatus: PreviewContractConstants.VerificationStatusNotBankVerified,
            provenanceStatus: PreviewContractConstants.ProvenanceStatusSyntheticPreview,
            overviewSource: PreviewContractConstants.OverviewSourceManual);
        Assert.True(valid.IsValid);

        AssertClientSafeError(
            PreviewQueryValidation.ValidatePreviewProvenance(false, false, "Not bank-verified", "synthetic_preview"),
            "INVALID_PREVIEW_PROVENANCE",
            "provenance");

        AssertClientSafeError(
            PreviewQueryValidation.ValidatePreviewProvenance(true, true, "Not bank-verified", "synthetic_preview"),
            "INVALID_PREVIEW_PROVENANCE",
            "provenance");

        AssertClientSafeError(
            PreviewQueryValidation.ValidatePreviewProvenance(true, false, "Bank verified", "synthetic_preview"),
            "INVALID_PREVIEW_PROVENANCE",
            "provenance");

        AssertClientSafeError(
            PreviewQueryValidation.ValidatePreviewProvenance(true, false, "Not bank-verified", "synthetic_preview", "verified_source"),
            "INVALID_PREVIEW_PROVENANCE",
            "overviewSource");
    }

    [Fact]
    public void RedactPrivateText_And_FilterAllowlistedActivityKeys_SanitizeSensitiveData()
    {
        var input = "Contact alice@example.com, PAN ABCDE1234F, Aadhaar 1234 5678 9012, phone +91 9876543210, token=mysecret123, upi_id: user@bank";
        var redacted = PreviewQueryValidation.RedactPrivateText(input, "fallback");

        Assert.DoesNotContain("alice@example.com", redacted);
        Assert.DoesNotContain("ABCDE1234F", redacted);
        Assert.DoesNotContain("1234 5678 9012", redacted);
        Assert.DoesNotContain("9876543210", redacted);
        Assert.DoesNotContain("mysecret123", redacted);
        Assert.Contains(PreviewContractConstants.RedactionPlaceholder, redacted);

        Assert.Equal("fallback", PreviewQueryValidation.RedactPrivateText("   ", "fallback"));

        var raw = new Dictionary<string, object?>
        {
            ["id"] = "activity-sample-draft-edit",
            ["actionKind"] = "draft_updated",
            ["label"] = "Sample draft",
            ["rawAccountNumber"] = "000111222333",
            ["pan"] = "ABCDE1234F",
            ["internalSecret"] = "do-not-expose"
        };
        var filtered = PreviewQueryValidation.FilterAllowlistedActivityKeys(raw);
        Assert.Equal(3, filtered.Count);
        Assert.True(filtered.ContainsKey("id"));
        Assert.False(filtered.ContainsKey("rawAccountNumber"));
        Assert.False(filtered.ContainsKey("pan"));
        Assert.False(filtered.ContainsKey("internalSecret"));
    }

    [Fact]
    public void CompositeQueryValidators_And_Scenarios_ValidatePositiveAndNegativeInputs()
    {
        var dueOk = PreviewQueryValidation.ValidateUpcomingDueQuery(null, null, null);
        Assert.True(dueOk.IsValid);
        Assert.Equal(20, dueOk.Value!.Limit);
        Assert.Equal("2026-11-18", dueOk.Value.ReferenceDate);
        Assert.Equal("sample_list", dueOk.Value.Scenario);

        AssertClientSafeError(
            PreviewQueryValidation.ValidateUpcomingDueQuery(10, "2026-02-30", "overdue_boundary"),
            "INVALID_REFERENCE_DATE",
            "referenceDate");

        AssertClientSafeError(
            PreviewQueryValidation.ValidateUpcomingDueQuery(10, "2026-11-18", "autopay"),
            "INVALID_SCENARIO",
            "scenario");

        var activityOk = PreviewQueryValidation.ValidateActivityQuery(5, 10, "oldest_first", "missing_dates");
        Assert.True(activityOk.IsValid);
        Assert.Equal(5, activityOk.Value!.Limit);
        Assert.Equal(10, activityOk.Value.Offset);
        Assert.Equal("oldest_first", activityOk.Value.SortOrder);
        Assert.Equal("missing_dates", activityOk.Value.Scenario);

        AssertClientSafeError(
            PreviewQueryValidation.ValidateActivityQuery(5, 0, "newest_first", "unknown"),
            "INVALID_SCENARIO",
            "scenario");

        Assert.True(PreviewQueryValidation.ValidateActivityActionKind("draft_created").IsValid);
        AssertClientSafeError(
            PreviewQueryValidation.ValidateActivityActionKind("payment_sent"),
            "INVALID_ACTION_KIND",
            "actionKind");
    }

    [Fact]
    public void PreviewDomainModels_RepresentContractRecordsWithoutAlterationToOverview()
    {
        var overview = new SyntheticOverviewService().GetOverview();
        Assert.Equal("INR", overview.Currency);
        Assert.Null(overview.TotalOutstandingPaise);
        Assert.Null(overview.AsOf);
        Assert.Equal("unavailable", overview.Source);

        var sourceItem = new PreviewSourceItem(
            "fixture-housing-loan",
            "Simulated Housing Loan",
            "Secured Housing",
            "INR",
            "250000000",
            "2200000",
            "2026-10-01",
            "Sample fixture",
            "8.50% p.a. (sample)",
            "Synthetic local preview only",
            "Sample details",
            true,
            "Sample",
            "Sample · Simulated Housing Loan",
            false,
            PreviewContractConstants.VerificationStatusNotBankVerified,
            PreviewContractConstants.ProvenanceStatusSyntheticPreview,
            true);

        var detail = new PreviewSourceDetail(
            sourceItem,
            new PreviewSourceProvenance(
                sourceItem.Id,
                "Schedule preview",
                sourceItem.AsOfDate,
                "01 Oct 2026",
                ["Synthetic local preview fixture only"],
                false,
                PreviewContractConstants.VerificationStatusNotBankVerified,
                PreviewContractConstants.ProvenanceStatusSyntheticPreview,
                new Overview("INR", sourceItem.OutstandingPaise, new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero), "manual")),
            true,
            true);

        Assert.True(detail.IsSynthetic);
        Assert.True(detail.IsReadOnlyPreview);
        Assert.False(detail.Provenance.IsVerifiedSource);
        Assert.Equal("manual", detail.Provenance.AmountOverview.Source);
    }
}
