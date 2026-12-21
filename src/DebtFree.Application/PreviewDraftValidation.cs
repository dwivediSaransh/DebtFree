namespace DebtFree.Application;

using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using DebtFree.Domain;

public static class PreviewDraftValidation
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex PaiseRegex = new(
        PreviewContractConstants.PaisePattern,
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex CalendarDateRegex = new(
        PreviewContractConstants.CalendarDatePattern,
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex ControlCharsRegex = new(
        @"[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex HtmlTagsRegex = new(
        @"<[^>]*>",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex AadhaarRegex = new(
        @"\b\d{4}[\s-]\d{4}[\s-]\d{4}\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex PanRegex = new(
        @"\b[A-Z]{5}\d{4}[A-Z]\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex IndianPhoneRegex = new(
        @"(?:\+91[\s-]?)?\b[6-9]\d{9}\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex EmailRegex = new(
        @"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex CredentialKvRegex = new(
        @"\b(?:token|secret|password|api[_-]?key|account[_-]?number|upi[_-]?id)\s*[:=]\s*\S+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex ForbiddenCredentialTextRegex = new(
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

    public static readonly BigInteger MaxPaiseValue = BigInteger.Parse(PreviewContractConstants.MaxValuePaise, CultureInfo.InvariantCulture);

    public static (bool IsValid, string? Value, DraftFieldError? Error) ValidateLabel(string? rawLabel)
    {
        if (rawLabel is null || string.IsNullOrWhiteSpace(rawLabel))
        {
            return (false, null, new DraftFieldError(
                "label",
                "required",
                "Draft label is required. Enter a descriptive name for this debt.",
                "Draft label validation error: Draft label is required"));
        }

        var trimmed = rawLabel.Trim();

        if (trimmed.Length > PreviewDraftConstants.MaxLabelLength)
        {
            return (false, null, new DraftFieldError(
                "label",
                "overflow",
                $"Draft label exceeds maximum supported length of {PreviewDraftConstants.MaxLabelLength} characters.",
                $"Draft label validation error: Draft label exceeds maximum supported length of {PreviewDraftConstants.MaxLabelLength} characters"));
        }

        if (ControlCharsRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "invalid_format",
                "Input contains forbidden control characters.",
                "Draft label validation error: Input contains forbidden control characters"));
        }

        if (HtmlTagsRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "invalid_format",
                "Input contains HTML or script markup tags.",
                "Draft label validation error: Input contains HTML or script markup tags"));
        }

        if (AadhaarRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "rejected_pii",
                "Input contains sensitive identifier pattern (Aadhaar). PII cannot be included in draft preview.",
                "Draft label validation error: Sensitive identifier pattern (PII) rejected"));
        }

        if (PanRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "rejected_pii",
                "Input contains sensitive tax identifier pattern (PAN). PII cannot be included in draft preview.",
                "Draft label validation error: Sensitive identifier pattern (PII) rejected"));
        }

        if (IndianPhoneRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "rejected_pii",
                "Input contains phone number pattern. Personal contact details cannot be included in draft preview.",
                "Draft label validation error: Personal contact details rejected"));
        }

        if (EmailRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "rejected_pii",
                "Input contains email address pattern. Personal contact details cannot be included in draft preview.",
                "Draft label validation error: Personal contact details rejected"));
        }

        if (CredentialKvRegex.IsMatch(trimmed) || ForbiddenCredentialTextRegex.IsMatch(trimmed))
        {
            return (false, null, new DraftFieldError(
                "label",
                "rejected_pii",
                "Input contains sensitive credential or account token pattern.",
                "Draft label validation error: Sensitive credential pattern rejected"));
        }

        foreach (var brandRegex in ForbiddenBankBrandRegexes)
        {
            if (brandRegex.IsMatch(trimmed))
            {
                return (false, null, new DraftFieldError(
                    "label",
                    "rejected_pii",
                    "Input contains forbidden bank brand or institutional name.",
                    "Draft label validation error: Institutional affiliation rejected"));
            }
        }

        return (true, trimmed, null);
    }

    public static AmountValidationResult ValidatePaiseAmount(string? amountPaise)
    {
        if (amountPaise is null || string.IsNullOrWhiteSpace(amountPaise))
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "blank",
                    "Draft amount is required. Enter a positive number in rupees.",
                    "Draft amount validation error: Draft amount is required"));
        }

        var trimmed = amountPaise.Trim();

        if (trimmed.StartsWith('-') || trimmed.Contains('-'))
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "negative",
                    "Enter a valid positive number for the amount (e.g. 50000 or 15000.50). Amount cannot be negative.",
                    "Draft amount validation error: Amount cannot be negative. Enter a valid positive number for the amount"));
        }

        if (trimmed.Contains('.') || trimmed.Contains(','))
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "decimal",
                    "Amount has invalid decimal format. Enter whole rupees before decimal and up to two decimal digits (e.g. 50000 or 15000.50).",
                    "Draft amount validation error: Amount has invalid decimal format"));
        }

        if (trimmed == "0")
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "zero",
                    "Amount must be greater than zero. Enter a valid positive number for the amount.",
                    "Draft amount validation error: Amount must be greater than zero"));
        }

        if (!PaiseRegex.IsMatch(trimmed))
        {
            if (trimmed.Length > 18)
            {
                return new AmountValidationResult(
                    false,
                    null,
                    new DraftFieldError(
                        "amount",
                        "overflow",
                        $"Amount exceeds maximum supported limit of ₹{PreviewDraftConstants.MaxRupeesDisplay}.",
                        "Draft amount validation error: Amount exceeds maximum supported limit"));
            }

            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "invalid",
                    "Enter a valid positive number for the amount (e.g. 50000 or 15000.50).",
                    "Draft amount validation error: Enter a valid positive number for the amount"));
        }

        if (BigInteger.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var bi))
        {
            if (bi > MaxPaiseValue)
            {
                return new AmountValidationResult(
                    false,
                    null,
                    new DraftFieldError(
                        "amount",
                        "overflow",
                        $"Amount exceeds maximum supported limit of ₹{PreviewDraftConstants.MaxRupeesDisplay}.",
                        "Draft amount validation error: Amount exceeds maximum supported limit"));
            }

            if (bi <= BigInteger.Zero)
            {
                return new AmountValidationResult(
                    false,
                    null,
                    new DraftFieldError(
                        "amount",
                        "zero",
                        "Amount must be greater than zero. Enter a valid positive number for the amount.",
                        "Draft amount validation error: Amount must be greater than zero"));
            }
        }

        return new AmountValidationResult(true, trimmed, null);
    }

    public static AmountValidationResult ValidateRupeeAmount(string? amountStr)
    {
        if (amountStr is null || string.IsNullOrWhiteSpace(amountStr))
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "blank",
                    "Draft amount is required. Enter a positive number in rupees.",
                    "Draft amount validation error: Draft amount is required"));
        }

        var trimmed = amountStr.Trim();

        if (trimmed.StartsWith('-') || trimmed.Contains('-'))
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "negative",
                    "Enter a valid positive number for the amount (e.g. 50000 or 15000.50). Amount cannot be negative.",
                    "Draft amount validation error: Amount cannot be negative. Enter a valid positive number for the amount"));
        }

        var cleaned = trimmed.Replace(",", "");

        var dotCount = cleaned.Count(c => c == '.');
        if (dotCount > 1)
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "decimal",
                    "Amount has invalid decimal format. Enter whole rupees before decimal and up to two decimal digits (e.g. 50000 or 15000.50).",
                    "Draft amount validation error: Amount has invalid decimal format"));
        }

        if (cleaned.Contains('.'))
        {
            var parts = cleaned.Split('.');
            var rupeesPart = parts[0];
            var decimalPart = parts[1];

            if (string.IsNullOrEmpty(rupeesPart) || string.IsNullOrEmpty(decimalPart))
            {
                return new AmountValidationResult(
                    false,
                    null,
                    new DraftFieldError(
                        "amount",
                        "decimal",
                        "Amount has invalid decimal format. Enter whole rupees before decimal and up to two decimal digits (e.g. 50000 or 15000.50).",
                        "Draft amount validation error: Amount has invalid decimal format"));
            }

            if (decimalPart.Length > 2)
            {
                return new AmountValidationResult(
                    false,
                    null,
                    new DraftFieldError(
                        "amount",
                        "decimal",
                        "Amount has invalid decimal places. Enter at most two decimal places for paise (e.g. 50000 or 15000.50).",
                        "Draft amount validation error: Amount has invalid decimal places (maximum two decimal places)"));
            }
        }

        if (!Regex.IsMatch(cleaned, @"^\d+(\.\d{1,2})?$"))
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "invalid",
                    "Enter a valid positive number for the amount (e.g. 50000 or 15000.50).",
                    "Draft amount validation error: Enter a valid positive number for the amount"));
        }

        var splitParts = cleaned.Split('.');
        var wholeRupees = splitParts[0];
        var paiseFraction = splitParts.Length > 1 ? splitParts[1] : "";
        var paddedPaise = paiseFraction.PadRight(2, '0');

        if (wholeRupees.Length > 17)
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "overflow",
                    $"Amount exceeds maximum supported limit of ₹{PreviewDraftConstants.MaxRupeesDisplay}.",
                    "Draft amount validation error: Amount exceeds maximum supported limit"));
        }

        var total = BigInteger.Parse(wholeRupees, CultureInfo.InvariantCulture) * 100 + BigInteger.Parse(paddedPaise, CultureInfo.InvariantCulture);

        if (total > MaxPaiseValue)
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "overflow",
                    $"Amount exceeds maximum supported limit of ₹{PreviewDraftConstants.MaxRupeesDisplay}.",
                    "Draft amount validation error: Amount exceeds maximum supported limit"));
        }

        if (total <= BigInteger.Zero)
        {
            return new AmountValidationResult(
                false,
                null,
                new DraftFieldError(
                    "amount",
                    "zero",
                    "Amount must be greater than zero. Enter a valid positive number for the amount.",
                    "Draft amount validation error: Amount must be greater than zero"));
        }

        return new AmountValidationResult(true, total.ToString(CultureInfo.InvariantCulture), null);
    }

    public static DueDateValidationResult ValidateDueDate(
        string? dueDateStr,
        string referenceDate = PreviewContractConstants.DefaultReferenceDate)
    {
        if (dueDateStr is null || string.IsNullOrWhiteSpace(dueDateStr))
        {
            return new DueDateValidationResult(
                true,
                null,
                "Not specified",
                true,
                false,
                null);
        }

        var trimmed = dueDateStr.Trim();

        if (!CalendarDateRegex.IsMatch(trimmed))
        {
            return new DueDateValidationResult(
                false,
                null,
                "Not specified",
                true,
                false,
                new DraftFieldError(
                    "dueDate",
                    "invalid_format",
                    "Due date must be in YYYY-MM-DD format (or leave empty).",
                    "Draft due date validation error: Due date must be in YYYY-MM-DD format"));
        }

        var parts = trimmed.Split('-');
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
        {
            return new DueDateValidationResult(
                false,
                null,
                "Not specified",
                true,
                false,
                new DraftFieldError(
                    "dueDate",
                    "invalid_date",
                    "Due date is not a valid calendar date.",
                    "Draft due date validation error: Due date is not a valid calendar date"));
        }

        if (year < PreviewContractConstants.MinCalendarYear ||
            year > PreviewContractConstants.MaxCalendarYear ||
            month < 1 || month > 12 ||
            day < 1 || day > 31)
        {
            return new DueDateValidationResult(
                false,
                null,
                "Not specified",
                true,
                false,
                new DraftFieldError(
                    "dueDate",
                    "invalid_date",
                    "Due date is not a valid calendar date.",
                    "Draft due date validation error: Due date is not a valid calendar date"));
        }

        if (!DateTime.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return new DueDateValidationResult(
                false,
                null,
                "Not specified",
                true,
                false,
                new DraftFieldError(
                    "dueDate",
                    "invalid_date",
                    "Due date is not a valid calendar date.",
                    "Draft due date validation error: Due date is not a valid calendar date"));
        }

        var dueDateDisplay = parsedDate.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

        var refYmd = string.IsNullOrWhiteSpace(referenceDate)
            ? PreviewContractConstants.DefaultReferenceDate
            : referenceDate.Trim();

        var isOverdue = string.CompareOrdinal(trimmed, refYmd) < 0;

        return new DueDateValidationResult(
            true,
            trimmed,
            dueDateDisplay,
            false,
            isOverdue,
            null);
    }

    public static (bool IsValid, string? Value, DraftFieldError? Error) ValidateCurrency(
        string? currency,
        string fieldName = "currency")
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            return (true, PreviewContractConstants.DefaultCurrency, null);
        }

        if (!string.Equals(currency, PreviewContractConstants.DefaultCurrency, StringComparison.Ordinal))
        {
            return (false, null, new DraftFieldError(
                fieldName,
                "invalid_currency",
                "Currency must be INR.",
                "Draft currency validation error: Currency must be INR"));
        }

        return (true, currency, null);
    }

    public static string FormatPaise(string? paise)
    {
        if (paise is null)
        {
            return "Not available";
        }

        if (!PaiseRegex.IsMatch(paise))
        {
            throw new ArgumentException("Invalid money display value", nameof(paise));
        }

        var value = BigInteger.Parse(paise, CultureInfo.InvariantCulture);
        var whole = value / 100;
        var rem = value % 100;
        var culture = CultureInfo.GetCultureInfo("en-IN");
        var formattedRupees = whole.ToString("#,##0", culture);
        return $"₹{formattedRupees}.{rem:D2}";
    }

    public static string? ParsePaiseFromRupees(string? amountStr)
    {
        var result = ValidateRupeeAmount(amountStr);
        return result.IsValid ? result.ParsedPaise : null;
    }

    public static string PaiseToRupeeString(string paise)
    {
        if (!PaiseRegex.IsMatch(paise))
        {
            throw new ArgumentException("Invalid paise string", nameof(paise));
        }

        var p = BigInteger.Parse(paise, CultureInfo.InvariantCulture);
        var whole = p / 100;
        var rem = p % 100;
        return rem == BigInteger.Zero ? whole.ToString(CultureInfo.InvariantCulture) : $"{whole}.{rem:D2}";
    }

    public static PreviewDraftValidationResult ValidateDraft(
        string? label,
        string? amountPaise,
        string? dueDate = null,
        string? currency = PreviewContractConstants.DefaultCurrency,
        string referenceDate = PreviewContractConstants.DefaultReferenceDate)
    {
        var errors = new List<DraftFieldError>();

        var labelRes = ValidateLabel(label);
        if (!labelRes.IsValid && labelRes.Error is not null)
        {
            errors.Add(labelRes.Error);
        }

        var amountRes = ValidatePaiseAmount(amountPaise);
        if (!amountRes.IsValid && amountRes.Error is not null)
        {
            errors.Add(amountRes.Error);
        }

        var dueRes = ValidateDueDate(dueDate, referenceDate);
        if (!dueRes.IsValid && dueRes.Error is not null)
        {
            errors.Add(dueRes.Error);
        }

        var currRes = ValidateCurrency(currency);
        if (!currRes.IsValid && currRes.Error is not null)
        {
            errors.Add(currRes.Error);
        }

        var isValid = errors.Count == 0;
        var validLabel = labelRes.IsValid ? labelRes.Value : (string.IsNullOrWhiteSpace(label) ? null : label.Trim());
        var validCurrency = currRes.IsValid ? currRes.Value! : PreviewContractConstants.DefaultCurrency;
        var validAmountPaise = amountRes.IsValid ? amountRes.ParsedPaise : null;
        var formattedAmount = validAmountPaise is not null ? FormatPaise(validAmountPaise) : "Not available";
        var validDueDate = dueRes.SanitizedDueDate;
        var dueDateDisplay = dueRes.DueDateDisplay;
        var isDateUnknown = dueRes.IsDateUnknown;
        var isOverdue = dueRes.IsOverdue;

        return new PreviewDraftValidationResult(
            IsValid: isValid,
            Label: validLabel,
            Currency: validCurrency,
            AmountPaise: validAmountPaise,
            FormattedAmount: formattedAmount,
            DueDate: validDueDate,
            DueDateDisplay: dueDateDisplay,
            IsDateUnknown: isDateUnknown,
            IsOverdue: isOverdue,
            Errors: errors.AsReadOnly(),
            IsSynthetic: true,
            IsReadOnlyPreview: true,
            IsNonTransactional: true,
            BoundaryNotice: PreviewDraftConstants.SampleDraftNotice);
    }

    public static PreviewDraftValidationResult ValidateDraftInput(
        DraftDebtInput input,
        string referenceDate = PreviewContractConstants.DefaultReferenceDate)
    {
        return ValidateDraft(
            input.Label,
            input.Amount,
            input.DueDate,
            input.Currency,
            referenceDate);
    }

    public static bool IsClientSafeErrorMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        string[] forbiddenTokens =
        [
            "Exception",
            "StackTrace",
            "InvalidOperationException",
            "ArgumentException",
            ":\\",
            "/Users/",
            "C:/"
        ];

        foreach (var token in forbiddenTokens)
        {
            if (message.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}
