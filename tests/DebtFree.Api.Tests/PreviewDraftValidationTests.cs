namespace DebtFree.Api.Tests;

using DebtFree.Application;
using DebtFree.Domain;
using Xunit;

public class PreviewDraftValidationTests
{
    private static void AssertFieldError(
        DraftFieldError? error,
        string expectedField,
        string expectedCode,
        string? sensitiveInputNotEchoed = null)
    {
        Assert.NotNull(error);
        Assert.Equal(expectedField, error!.Field);
        Assert.Equal(expectedCode, error.Code);
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(error.Message));
        Assert.True(PreviewDraftValidation.IsClientSafeErrorMessage(error.AccessibilityMessage));

        if (!string.IsNullOrEmpty(sensitiveInputNotEchoed))
        {
            Assert.DoesNotContain(sensitiveInputNotEchoed, error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(sensitiveInputNotEchoed, error.AccessibilityMessage, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("Personal Loan")]
    [InlineData("Credit Card Outstanding")]
    [InlineData("Medical Store Credit 2026")]
    [InlineData("Friend's Help - Hand Loan")]
    public void ValidateLabel_AcceptsValidDescriptiveLabels(string validLabel)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(validLabel);
        Assert.True(isValid);
        Assert.Equal(validLabel, value);
        Assert.Null(error);
    }

    [Fact]
    public void ValidateLabel_Accepts100CharBoundaryAndTrimsWhitespace()
    {
        var exact100 = new string('A', 100);
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel($"   {exact100}   ");
        Assert.True(isValid);
        Assert.Equal(exact100, value);
        Assert.Null(error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void ValidateLabel_RejectsNullEmptyOrWhitespace(string? blankLabel)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(blankLabel);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "required");
    }

    [Fact]
    public void ValidateLabel_RejectsOverflowBeyond100Chars()
    {
        var overflow101 = new string('B', 101);
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(overflow101);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "overflow");
    }

    [Theory]
    [InlineData("Loan\u0000Name")]
    [InlineData("Debt\u0008Entry")]
    [InlineData("Hostile\u001FChars")]
    [InlineData("Card\u007FEntry")]
    public void ValidateLabel_RejectsHostileControlCharacters(string hostileInput)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(hostileInput);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "invalid_format");
    }

    [Theory]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("<b>Creditor</b>")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("Text with <tag> inside")]
    public void ValidateLabel_RejectsHtmlAndScriptMarkupTags(string htmlInput)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(htmlInput);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "invalid_format");
    }

    [Theory]
    [InlineData("Aadhaar 1234 5678 9012 loan", "1234 5678 9012")]
    [InlineData("Debt 1234-5678-9012", "1234-5678-9012")]
    public void ValidateLabel_RejectsAadhaarPatternWithoutEchoingPII(string inputWithPii, string sensitivePattern)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(inputWithPii);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii", sensitivePattern);
    }

    [Theory]
    [InlineData("Tax liability ABCDE1234F", "ABCDE1234F")]
    [InlineData("PAN: ABCDE1234F card", "ABCDE1234F")]
    public void ValidateLabel_RejectsPanPatternWithoutEchoingPII(string inputWithPii, string sensitivePattern)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(inputWithPii);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii", sensitivePattern);
    }

    [Theory]
    [InlineData("Contact 9876543210 loan", "9876543210")]
    [InlineData("Call +91 9876543210 debt", "+91 9876543210")]
    [InlineData("Phone +91-9876543210 due", "+91-9876543210")]
    public void ValidateLabel_RejectsIndianPhonePatternWithoutEchoingPII(string inputWithPii, string sensitivePattern)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(inputWithPii);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii", sensitivePattern);
    }

    [Theory]
    [InlineData("Borrower borrower@example.com", "borrower@example.com")]
    [InlineData("Notice to john.doe@bank.org", "john.doe@bank.org")]
    public void ValidateLabel_RejectsEmailPatternWithoutEchoingPII(string inputWithPii, string sensitivePattern)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(inputWithPii);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii", sensitivePattern);
    }

    [Theory]
    [InlineData("api_key: secret123456")]
    [InlineData("token=xyz987654")]
    [InlineData("password: SuperSecretPassword1")]
    [InlineData("account_number: 123456789")]
    [InlineData("upi_id: user@okaxis")]
    public void ValidateLabel_RejectsCredentialKvPatterns(string credentialInput)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(credentialInput);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii");
    }

    [Theory]
    [InlineData("HDFC Credit Card")]
    [InlineData("SBI Personal Loan")]
    [InlineData("ICICI Home Loan")]
    [InlineData("Axis Bank Overdraft")]
    [InlineData("Kotak Mahindra Card")]
    [InlineData("Citibank Personal Line")]
    public void ValidateLabel_RejectsForbiddenBankBrands(string bankLabel)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(bankLabel);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii");
    }

    [Theory]
    [InlineData("Bearer token authentication debt")]
    [InlineData("JWT_token verification loan")]
    [InlineData("Access_token key")]
    public void ValidateLabel_RejectsForbiddenCredentialTokens(string tokenLabel)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateLabel(tokenLabel);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "label", "rejected_pii");
    }

    [Theory]
    [InlineData("1")]
    [InlineData("100")]
    [InlineData("50000")]
    [InlineData("1500050")]
    [InlineData("9007199254740993")]
    [InlineData("999999999999999999")]
    public void ValidatePaiseAmount_AcceptsValidPositiveIntegerPaiseStrings(string validPaise)
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount(validPaise);
        Assert.True(result.IsValid);
        Assert.Equal(validPaise, result.ParsedPaise);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ValidatePaiseAmount_RejectsZero_CannotCreateZeroBalanceDraft()
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount("0");
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "zero");
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("-500")]
    [InlineData("-1500050")]
    public void ValidatePaiseAmount_RejectsNegatives(string negative)
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount(negative);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "negative");
    }

    [Theory]
    [InlineData("100.50")]
    [InlineData("1.5")]
    [InlineData("0.05")]
    [InlineData("1.2.3")]
    public void ValidatePaiseAmount_RejectsDecimalsInPaiseWireString(string decimalInput)
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount(decimalInput);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "decimal");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidatePaiseAmount_RejectsBlankOrNull(string? blank)
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount(blank);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "blank");
    }

    [Theory]
    [InlineData("1000000000000000000")]
    [InlineData("9999999999999999999")]
    public void ValidatePaiseAmount_RejectsOverflowBeyond18Digits(string overflow)
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount(overflow);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "overflow");
    }

    [Theory]
    [InlineData("01")]
    [InlineData("00")]
    [InlineData("007")]
    [InlineData("123abc")]
    [InlineData("₹500")]
    [InlineData("\u0661\u0662")]
    public void ValidatePaiseAmount_RejectsInvalidFormatAndLeadingZeros(string invalid)
    {
        var result = PreviewDraftValidation.ValidatePaiseAmount(invalid);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "invalid");
    }

    [Theory]
    [InlineData("500", "50000")]
    [InlineData("15000.50", "1500050")]
    [InlineData("15000.5", "1500050")]
    [InlineData("0.01", "1")]
    [InlineData("0.50", "50")]
    [InlineData("15,000.50", "1500050")]
    [InlineData("9999999999999999.99", "999999999999999999")]
    public void ValidateRupeeAmount_ConvertsValidRupeesToPaiseWithoutFloatingPointError(string rupees, string expectedPaise)
    {
        var result = PreviewDraftValidation.ValidateRupeeAmount(rupees);
        Assert.True(result.IsValid);
        Assert.Equal(expectedPaise, result.ParsedPaise);
        Assert.Null(result.Error);

        var parsed = PreviewDraftValidation.ParsePaiseFromRupees(rupees);
        Assert.Equal(expectedPaise, parsed);
    }

    [Theory]
    [InlineData("15000.555")]
    [InlineData("100.1234")]
    public void ValidateRupeeAmount_RejectsMoreThanTwoDecimals(string invalidDecimals)
    {
        var result = PreviewDraftValidation.ValidateRupeeAmount(invalidDecimals);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "decimal");
    }

    [Theory]
    [InlineData("15000.")]
    [InlineData(".50")]
    [InlineData("1.2.3")]
    public void ValidateRupeeAmount_RejectsMalformedDecimals(string malformedDecimal)
    {
        var result = PreviewDraftValidation.ValidateRupeeAmount(malformedDecimal);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "decimal");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("0.0")]
    public void ValidateRupeeAmount_RejectsZeroRupees(string zeroRupees)
    {
        var result = PreviewDraftValidation.ValidateRupeeAmount(zeroRupees);
        Assert.False(result.IsValid);
        Assert.Null(result.ParsedPaise);
        AssertFieldError(result.Error, "amount", "zero");
    }

    [Fact]
    public void PaiseToRupeeString_ConvertsPaiseBackToRupeesAccurately()
    {
        Assert.Equal("15000.50", PreviewDraftValidation.PaiseToRupeeString("1500050"));
        Assert.Equal("500", PreviewDraftValidation.PaiseToRupeeString("50000"));
        Assert.Equal("0.01", PreviewDraftValidation.PaiseToRupeeString("1"));
        Assert.Equal("0", PreviewDraftValidation.PaiseToRupeeString("0"));
        Assert.Equal("9999999999999999.99", PreviewDraftValidation.PaiseToRupeeString("999999999999999999"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateDueDate_PermitsOmittedOrBlankDueDateAsUnknownNotOverdue(string? emptyDueDate)
    {
        var result = PreviewDraftValidation.ValidateDueDate(emptyDueDate);
        Assert.True(result.IsValid);
        Assert.Null(result.SanitizedDueDate);
        Assert.Equal("Not specified", result.DueDateDisplay);
        Assert.True(result.IsDateUnknown);
        Assert.False(result.IsOverdue);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ValidateDueDate_AcceptsValidCalendarDateAndFormatsDisplay()
    {
        var result = PreviewDraftValidation.ValidateDueDate("2026-12-15", referenceDate: "2026-11-18");
        Assert.True(result.IsValid);
        Assert.Equal("2026-12-15", result.SanitizedDueDate);
        Assert.Equal("15 Dec 2026", result.DueDateDisplay);
        Assert.False(result.IsDateUnknown);
        Assert.False(result.IsOverdue);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ValidateDueDate_CorrectlyFlagsOverdueComparedToDeterministicReference()
    {
        var overdue = PreviewDraftValidation.ValidateDueDate("2026-11-10", referenceDate: "2026-11-18");
        Assert.True(overdue.IsValid);
        Assert.Equal("2026-11-10", overdue.SanitizedDueDate);
        Assert.True(overdue.IsOverdue);

        var today = PreviewDraftValidation.ValidateDueDate("2026-11-18", referenceDate: "2026-11-18");
        Assert.True(today.IsValid);
        Assert.False(today.IsOverdue);

        var future = PreviewDraftValidation.ValidateDueDate("2026-11-25", referenceDate: "2026-11-18");
        Assert.True(future.IsValid);
        Assert.False(future.IsOverdue);
    }

    [Theory]
    [InlineData("2026/12/15")]
    [InlineData("15-12-2026")]
    [InlineData("2026-1-1")]
    [InlineData("not-a-date")]
    public void ValidateDueDate_RejectsInvalidFormat(string badFormat)
    {
        var result = PreviewDraftValidation.ValidateDueDate(badFormat);
        Assert.False(result.IsValid);
        Assert.Null(result.SanitizedDueDate);
        AssertFieldError(result.Error, "dueDate", "invalid_format");
    }

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("2026-13-45")]
    [InlineData("2026-04-31")]
    [InlineData("2025-02-29")]
    [InlineData("1899-12-31")]
    [InlineData("2101-01-01")]
    public void ValidateDueDate_RejectsInvalidCalendarDatesAndYearBoundaries(string badDate)
    {
        var result = PreviewDraftValidation.ValidateDueDate(badDate);
        Assert.False(result.IsValid);
        Assert.Null(result.SanitizedDueDate);
        AssertFieldError(result.Error, "dueDate", "invalid_date");
    }

    [Fact]
    public void ValidateDueDate_AcceptsLeapYearDate()
    {
        var result = PreviewDraftValidation.ValidateDueDate("2024-02-29");
        Assert.True(result.IsValid);
        Assert.Equal("2024-02-29", result.SanitizedDueDate);
        Assert.Equal("29 Feb 2024", result.DueDateDisplay);
    }

    [Theory]
    [InlineData("INR")]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateCurrency_AcceptsInrByDefault(string? currency)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateCurrency(currency);
        Assert.True(isValid);
        Assert.Equal("INR", value);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("GBP")]
    public void ValidateCurrency_RejectsNonInrCurrencies(string nonInr)
    {
        var (isValid, value, error) = PreviewDraftValidation.ValidateCurrency(nonInr);
        Assert.False(isValid);
        Assert.Null(value);
        AssertFieldError(error, "currency", "invalid_currency");
    }

    [Theory]
    [InlineData("0", "₹0.00")]
    [InlineData("1", "₹0.01")]
    [InlineData("100", "₹1.00")]
    [InlineData("50000", "₹500.00")]
    [InlineData("1500050", "₹15,000.50")]
    [InlineData("10000000", "₹1,00,000.00")]
    [InlineData("9007199254740993", "₹9,00,71,99,25,47,409.93")]
    [InlineData("999999999999999999", "₹9,99,99,99,99,99,99,999.99")]
    public void FormatPaise_FormatsPaiseToIndianRupeeDisplayString(string paise, string expectedFormatted)
    {
        var formatted = PreviewDraftValidation.FormatPaise(paise);
        Assert.Equal(expectedFormatted, formatted);
    }

    [Fact]
    public void FormatPaise_ReturnsNotAvailableForNull()
    {
        Assert.Equal("Not available", PreviewDraftValidation.FormatPaise(null));
    }

    [Fact]
    public void FormatPaise_ThrowsForMalformedString()
    {
        Assert.Throws<ArgumentException>(() => PreviewDraftValidation.FormatPaise("invalid"));
    }

    [Fact]
    public void ValidateDraft_ReturnsCompleteValidResultForCompliantInput()
    {
        var result = PreviewDraftValidation.ValidateDraft(
            label: "Medical Store Credit",
            amountPaise: "1500050",
            dueDate: "2026-12-15",
            currency: "INR",
            referenceDate: "2026-11-18");

        Assert.True(result.IsValid);
        Assert.Equal("Medical Store Credit", result.Label);
        Assert.Equal("INR", result.Currency);
        Assert.Equal("1500050", result.AmountPaise);
        Assert.Equal("₹15,000.50", result.FormattedAmount);
        Assert.Equal("2026-12-15", result.DueDate);
        Assert.Equal("15 Dec 2026", result.DueDateDisplay);
        Assert.False(result.IsDateUnknown);
        Assert.False(result.IsOverdue);
        Assert.Empty(result.Errors);
        Assert.True(result.IsSynthetic);
        Assert.True(result.IsReadOnlyPreview);
        Assert.True(result.IsNonTransactional);
        Assert.Equal(PreviewDraftConstants.SampleDraftNotice, result.BoundaryNotice);
    }

    [Fact]
    public void ValidateDraft_CollectsMultipleIndependentFieldErrorsDeterministically()
    {
        var result = PreviewDraftValidation.ValidateDraft(
            label: "",
            amountPaise: "0",
            dueDate: "2026-02-30",
            currency: "USD");

        Assert.False(result.IsValid);
        Assert.Equal(4, result.Errors.Count);

        Assert.Contains(result.Errors, e => e.Field == "label" && e.Code == "required");
        Assert.Contains(result.Errors, e => e.Field == "amount" && e.Code == "zero");
        Assert.Contains(result.Errors, e => e.Field == "dueDate" && e.Code == "invalid_date");
        Assert.Contains(result.Errors, e => e.Field == "currency" && e.Code == "invalid_currency");
    }

    [Fact]
    public void ValidateDraft_WithNullDueDate_PreservesDateAsUnknownAndNotOverdue()
    {
        var result = PreviewDraftValidation.ValidateDraft(
            label: "Emergency Credit",
            amountPaise: "50000",
            dueDate: null);

        Assert.True(result.IsValid);
        Assert.Null(result.DueDate);
        Assert.Equal("Not specified", result.DueDateDisplay);
        Assert.True(result.IsDateUnknown);
        Assert.False(result.IsOverdue);
    }

    [Fact]
    public void ValidateDraftInput_AcceptsRecordInputSeamlessly()
    {
        var input = new DraftDebtInput(
            Label: "Neighbor loan",
            Amount: "250000",
            DueDate: "2026-11-10");

        var result = PreviewDraftValidation.ValidateDraftInput(input, referenceDate: "2026-11-18");
        Assert.True(result.IsValid);
        Assert.Equal("Neighbor loan", result.Label);
        Assert.Equal("250000", result.AmountPaise);
        Assert.Equal("₹2,500.00", result.FormattedAmount);
        Assert.True(result.IsOverdue);
    }

    [Fact]
    public void PreviewDraftConstants_EnforcesTruthfulUnavailableBoundaryDisclosures()
    {
        Assert.Equal("UNAVAILABLE", PreviewDraftConstants.ProjectionStatusUnavailable);
        Assert.Equal("UNAVAILABLE", PreviewDraftConstants.AprStatusUnavailable);
        Assert.Equal("UNAVAILABLE", PreviewDraftConstants.CreditScoreStatusUnavailable);
        Assert.Equal("UNAVAILABLE", PreviewDraftConstants.BureauScoreStatusUnavailable);
        Assert.Equal("UNAVAILABLE", PreviewDraftConstants.StrategyRecommendationUnavailable);
        Assert.Equal("Unavailable in local preview", PreviewDraftConstants.ProjectedDebtFreeDateDisplayUnavailable);
        Assert.Equal("Unavailable in local preview", PreviewDraftConstants.EstimatedInterestDisplayUnavailable);
        Assert.Contains("No repayment recommendations", PreviewDraftConstants.RecommendationNotice);
    }
}
