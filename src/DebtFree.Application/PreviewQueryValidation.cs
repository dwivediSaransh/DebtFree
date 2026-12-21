namespace DebtFree.Application;

using System.Globalization;
using System.Text.RegularExpressions;
using DebtFree.Domain;

public static class PreviewQueryValidation
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    private static readonly Regex PaiseRegex = new(
        PreviewContractConstants.PaisePattern,
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex CalendarDateRegex = new(
        "^[0-9]{4}-[0-9]{2}-[0-9]{2}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex FixtureTimestampRegex = new(
        @"^([0-9]{4}-[0-9]{2}-[0-9]{2})(?:T([0-9]{2}):([0-9]{2})(?::([0-9]{2})(?:\.([0-9]{1,3}))?)?(Z|[+-][0-9]{2}:?[0-9]{2})?)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex IdentifierRegex = new(
        PreviewContractConstants.IdentifierPattern,
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex ForbiddenPrivateIdRegex = new(
        @"@|[0-9]{10,}|[A-Z]{5}[0-9]{4}[A-Z]|^(?:acct|account|pan|aadhaar|token|secret|phone|email|upi)[_-]",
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

    private static readonly IReadOnlyList<Regex> PrivateRedactionRegexes =
    [
        new(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout),
        new(@"\b[A-Z]{5}[0-9]{4}[A-Z]\b", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout),
        new(@"\b[0-9]{4}[\s-][0-9]{4}[\s-][0-9]{4}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout),
        new(@"(?:\+91[\s-]?)?\b[6-9][0-9]{9}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout),
        new(@"\b(?:token|secret|password|api[_-]?key|account[_-]?number|phone|email|upi[_-]?id)\s*[:=]\s*\S+", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout)
    ];

    private static readonly HashSet<string> AllowedSortOrders = new(PreviewContractConstants.AllowedSortOrders, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedUpcomingDueScenarios = new(PreviewContractConstants.AllowedUpcomingDueScenarios, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedActivityScenarios = new(PreviewContractConstants.AllowedActivityScenarios, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedActivityActionKinds = new(PreviewContractConstants.AllowedActivityActionKinds, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedActivityRawInputKeys = new(PreviewContractConstants.AllowedActivityRawInputKeys, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedOverviewSources = new(PreviewContractConstants.AllowedOverviewSources, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedPreviewOverviewSources = new(PreviewContractConstants.AllowedPreviewOverviewSources, StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedProvenanceStatuses = new(PreviewContractConstants.AllowedProvenanceStatuses, StringComparer.Ordinal);

    public static PreviewValidationResult<string?> ValidatePaise(
        string? value,
        bool allowNull = true,
        string fieldName = "amountPaise")
    {
        if (value is null)
        {
            return allowNull
                ? PreviewValidationResult<string?>.Success(null)
                : PreviewValidationResult<string?>.Failure(
                    "INVALID_PAISE_AMOUNT",
                    "Monetary paise string is required and cannot be null.",
                    fieldName);
        }

        if (!PaiseRegex.IsMatch(value))
        {
            return PreviewValidationResult<string?>.Failure(
                "INVALID_PAISE_AMOUNT",
                "Monetary value must be a non-negative integer paise string up to 18 digits without leading zeros.",
                fieldName);
        }

        return PreviewValidationResult<string?>.Success(value);
    }

    public static string? NormalizeOptionalPaiseOrNull(string? raw)
    {
        if (raw is null)
        {
            return null;
        }

        return PaiseRegex.IsMatch(raw) ? raw : null;
    }

    public static PreviewValidationResult<string> ValidateCurrency(
        string? currency,
        string fieldName = "currency")
    {
        if (!string.Equals(currency, PreviewContractConstants.DefaultCurrency, StringComparison.Ordinal))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_CURRENCY",
                "Currency must be INR.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(currency!);
    }

    public static PreviewValidationResult<Overview> ValidateOverview(
        Overview? overview,
        bool previewOnly = false)
    {
        if (overview is null)
        {
            return PreviewValidationResult<Overview>.Failure(
                "INVALID_OVERVIEW",
                "Overview payload cannot be null.",
                "overview");
        }

        var currencyResult = ValidateCurrency(overview.Currency, "currency");
        if (!currencyResult.IsValid)
        {
            return PreviewValidationResult<Overview>.Failure(
                currencyResult.Error!.Code,
                currencyResult.Error.Message,
                currencyResult.Error.Field);
        }

        var paiseResult = ValidatePaise(overview.TotalOutstandingPaise, allowNull: true, "totalOutstandingPaise");
        if (!paiseResult.IsValid)
        {
            return PreviewValidationResult<Overview>.Failure(
                paiseResult.Error!.Code,
                paiseResult.Error.Message,
                paiseResult.Error.Field);
        }

        var allowedSources = previewOnly ? AllowedPreviewOverviewSources : AllowedOverviewSources;
        if (string.IsNullOrEmpty(overview.Source) || !allowedSources.Contains(overview.Source))
        {
            return PreviewValidationResult<Overview>.Failure(
                "INVALID_OVERVIEW_SOURCE",
                previewOnly
                    ? "Preview overview source must be unavailable or manual."
                    : "Overview source must be unavailable, manual, or verified_source.",
                "source");
        }

        if (string.Equals(overview.Source, PreviewContractConstants.OverviewSourceUnavailable, StringComparison.Ordinal)
            && overview.TotalOutstandingPaise is not null)
        {
            return PreviewValidationResult<Overview>.Failure(
                "INVALID_OVERVIEW_STATE",
                "Unavailable balance must remain null.",
                "totalOutstandingPaise");
        }

        if (string.Equals(overview.Source, PreviewContractConstants.OverviewSourceVerified, StringComparison.Ordinal)
            && (overview.AsOf is null || overview.TotalOutstandingPaise is null))
        {
            return PreviewValidationResult<Overview>.Failure(
                "INVALID_OVERVIEW_STATE",
                "Verified source balance requires both amount and timestamp.",
                "overview");
        }

        return PreviewValidationResult<Overview>.Success(overview);
    }

    public static PreviewValidationResult<int> ValidateLimit(int? limit, string fieldName = "limit")
    {
        var effective = limit ?? PreviewContractConstants.DefaultLimit;
        if (effective < PreviewContractConstants.MinLimit || effective > PreviewContractConstants.MaxLimit)
        {
            return PreviewValidationResult<int>.Failure(
                "INVALID_LIMIT",
                $"Limit must be between {PreviewContractConstants.MinLimit} and {PreviewContractConstants.MaxLimit}.",
                fieldName);
        }

        return PreviewValidationResult<int>.Success(effective);
    }

    public static PreviewValidationResult<int> ValidateOffset(int? offset, string fieldName = "offset")
    {
        var effective = offset ?? PreviewContractConstants.DefaultOffset;
        if (effective < PreviewContractConstants.MinOffset || effective > PreviewContractConstants.MaxOffset)
        {
            return PreviewValidationResult<int>.Failure(
                "INVALID_OFFSET",
                $"Offset must be between {PreviewContractConstants.MinOffset} and {PreviewContractConstants.MaxOffset}.",
                fieldName);
        }

        return PreviewValidationResult<int>.Success(effective);
    }

    public static PreviewValidationResult<PreviewPaginationQuery> ValidatePagination(int? limit, int? offset)
    {
        var limitResult = ValidateLimit(limit);
        if (!limitResult.IsValid)
        {
            return PreviewValidationResult<PreviewPaginationQuery>.Failure(
                limitResult.Error!.Code,
                limitResult.Error.Message,
                limitResult.Error.Field);
        }

        var offsetResult = ValidateOffset(offset);
        if (!offsetResult.IsValid)
        {
            return PreviewValidationResult<PreviewPaginationQuery>.Failure(
                offsetResult.Error!.Code,
                offsetResult.Error.Message,
                offsetResult.Error.Field);
        }

        return PreviewValidationResult<PreviewPaginationQuery>.Success(
            new PreviewPaginationQuery(limitResult.Value, offsetResult.Value));
    }

    public static PreviewValidationResult<string> ValidateSortOrder(
        string? sortOrder,
        string fieldName = "sortOrder")
    {
        if (sortOrder is null)
        {
            return PreviewValidationResult<string>.Success(PreviewContractConstants.DefaultSortOrder);
        }

        if (!AllowedSortOrders.Contains(sortOrder))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SORT_ORDER",
                "Sort order must be newest_first or oldest_first.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(sortOrder);
    }

    public static PreviewValidationResult<string> ValidateUpcomingDueScenario(
        string? scenario,
        string fieldName = "scenario")
    {
        if (scenario is null)
        {
            return PreviewValidationResult<string>.Success(PreviewContractConstants.DefaultUpcomingDueScenario);
        }

        if (!AllowedUpcomingDueScenarios.Contains(scenario))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SCENARIO",
                "Upcoming-due scenario is not a supported preview scenario.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(scenario);
    }

    public static PreviewValidationResult<string> ValidateActivityScenario(
        string? scenario,
        string fieldName = "scenario")
    {
        if (scenario is null)
        {
            return PreviewValidationResult<string>.Success(PreviewContractConstants.DefaultActivityScenario);
        }

        if (!AllowedActivityScenarios.Contains(scenario))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_SCENARIO",
                "Activity scenario is not a supported preview scenario.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(scenario);
    }

    public static PreviewValidationResult<string> ValidateReferenceDate(
        string? referenceDate,
        string fieldName = "referenceDate")
    {
        if (referenceDate is null)
        {
            return PreviewValidationResult<string>.Success(PreviewContractConstants.DefaultReferenceDate);
        }

        var parsed = TryParseSafeCalendarDate(referenceDate);
        if (parsed is null)
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_REFERENCE_DATE",
                "Reference date must be a valid YYYY-MM-DD calendar date between 1900-01-01 and 2100-12-31.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(parsed.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    public static DateOnly? TryParseSafeCalendarDate(string? raw)
    {
        if (raw is null || !CalendarDateRegex.IsMatch(raw))
        {
            return null;
        }

        var year = int.Parse(raw.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture);
        var month = int.Parse(raw.AsSpan(5, 2), NumberStyles.None, CultureInfo.InvariantCulture);
        var day = int.Parse(raw.AsSpan(8, 2), NumberStyles.None, CultureInfo.InvariantCulture);

        if (year < PreviewContractConstants.MinCalendarYear || year > PreviewContractConstants.MaxCalendarYear)
        {
            return null;
        }

        if (month is < 1 or > 12)
        {
            return null;
        }

        if (day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return null;
        }

        return new DateOnly(year, month, day);
    }

    public static string? NormalizeCalendarDateOrNull(string? raw)
    {
        var parsed = TryParseSafeCalendarDate(raw?.Trim());
        return parsed?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static DateTimeOffset? TryParseSafeFixtureTimestamp(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        var match = FixtureTimestampRegex.Match(trimmed);
        if (!match.Success)
        {
            return null;
        }

        var date = TryParseSafeCalendarDate(match.Groups[1].Value);
        if (date is null)
        {
            return null;
        }

        if (!match.Groups[2].Success)
        {
            return new DateTimeOffset(date.Value.Year, date.Value.Month, date.Value.Day, 0, 0, 0, TimeSpan.Zero);
        }

        var hour = int.Parse(match.Groups[2].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
        var minute = int.Parse(match.Groups[3].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
        var second = match.Groups[4].Success
            ? int.Parse(match.Groups[4].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture)
            : 0;

        if (hour > 23 || minute > 59 || second > 59)
        {
            return null;
        }

        var millisecond = 0;
        if (match.Groups[5].Success)
        {
            var padded = match.Groups[5].Value.PadRight(3, '0');
            millisecond = int.Parse(padded, NumberStyles.None, CultureInfo.InvariantCulture);
        }

        var offset = TimeSpan.Zero;
        if (match.Groups[6].Success)
        {
            var offsetText = match.Groups[6].Value;
            if (!string.Equals(offsetText, "Z", StringComparison.Ordinal))
            {
                var sign = offsetText[0] == '-' ? -1 : 1;
                var digits = offsetText.AsSpan(1);
                var colonIndex = digits.IndexOf(':');
                var offsetHours = int.Parse(digits[..2], NumberStyles.None, CultureInfo.InvariantCulture);
                var offsetMinutes = int.Parse(
                    colonIndex >= 0 ? digits[(colonIndex + 1)..] : digits[2..],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture);

                if (offsetMinutes > 59 || offsetHours > 14 || (offsetHours == 14 && offsetMinutes > 0))
                {
                    return null;
                }

                offset = new TimeSpan(sign * offsetHours, sign * offsetMinutes, 0);
            }
        }

        return new DateTimeOffset(date.Value.Year, date.Value.Month, date.Value.Day, hour, minute, second, millisecond, offset);
    }

    public static PreviewValidationResult<string> ValidateIdentifier(
        string? id,
        string fieldName = "id")
    {
        if (string.IsNullOrEmpty(id)
            || id.Length > PreviewContractConstants.MaxIdentifierLength
            || !IdentifierRegex.IsMatch(id)
            || ForbiddenPrivateIdRegex.IsMatch(id))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_IDENTIFIER",
                "Identifier must be 1 to 64 safe synthetic characters (A-Z, a-z, 0-9, _, -) without private or account prefixes.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(id);
    }

    public static bool IsProviderNeutral(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        foreach (var brandRegex in ForbiddenBankBrandRegexes)
        {
            if (brandRegex.IsMatch(text))
            {
                return false;
            }
        }

        return !ForbiddenCredentialTextRegex.IsMatch(text);
    }

    public static PreviewValidationResult<string> ValidateProviderNeutrality(
        string? text,
        string fieldName = "text")
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_TEXT",
                "Text value is required and cannot be empty.",
                fieldName);
        }

        if (!IsProviderNeutral(text))
        {
            return PreviewValidationResult<string>.Failure(
                "FORBIDDEN_PROVIDER_OR_CREDENTIAL_TERM",
                "Synthetic preview text must remain provider-neutral and cannot contain real bank brands or credential tokens.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(text);
    }

    public static PreviewValidationResult<bool> ValidatePreviewProvenance(
        bool isSynthetic,
        bool isVerifiedSource,
        string? verificationStatus,
        string? provenanceStatus,
        string? overviewSource = null)
    {
        if (!isSynthetic
            || isVerifiedSource
            || !string.Equals(verificationStatus, PreviewContractConstants.VerificationStatusNotBankVerified, StringComparison.Ordinal)
            || string.IsNullOrEmpty(provenanceStatus)
            || !AllowedProvenanceStatuses.Contains(provenanceStatus))
        {
            return PreviewValidationResult<bool>.Failure(
                "INVALID_PREVIEW_PROVENANCE",
                "Preview provenance must remain synthetic, not bank-verified, and carry a supported preview status.",
                "provenance");
        }

        if (overviewSource is not null && !AllowedPreviewOverviewSources.Contains(overviewSource))
        {
            return PreviewValidationResult<bool>.Failure(
                "INVALID_PREVIEW_PROVENANCE",
                "Preview overview source cannot claim verified_source.",
                "overviewSource");
        }

        return PreviewValidationResult<bool>.Success(true);
    }

    public static string RedactPrivateText(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        var sanitized = raw.Trim();
        foreach (var regex in PrivateRedactionRegexes)
        {
            sanitized = regex.Replace(sanitized, PreviewContractConstants.RedactionPlaceholder);
        }

        return sanitized;
    }

    public static PreviewValidationResult<string> ValidateActivityActionKind(
        string? actionKind,
        string fieldName = "actionKind")
    {
        if (string.IsNullOrEmpty(actionKind) || !AllowedActivityActionKinds.Contains(actionKind))
        {
            return PreviewValidationResult<string>.Failure(
                "INVALID_ACTION_KIND",
                "Activity actionKind is not an allowed synthetic preview action.",
                fieldName);
        }

        return PreviewValidationResult<string>.Success(actionKind);
    }

    public static IReadOnlyDictionary<string, object?> FilterAllowlistedActivityKeys(
        IReadOnlyDictionary<string, object?>? raw)
    {
        if (raw is null || raw.Count == 0)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        var filtered = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var entry in raw)
        {
            if (AllowedActivityRawInputKeys.Contains(entry.Key))
            {
                filtered[entry.Key] = entry.Value;
            }
        }

        return filtered;
    }

    public static PreviewValidationResult<IReadOnlyList<PreviewActivityItem>> SortActivityItems(
        IEnumerable<PreviewActivityItem>? items,
        string? sortOrder)
    {
        var sortResult = ValidateSortOrder(sortOrder);
        if (!sortResult.IsValid)
        {
            return PreviewValidationResult<IReadOnlyList<PreviewActivityItem>>.Failure(
                sortResult.Error!.Code,
                sortResult.Error.Message,
                sortResult.Error.Field);
        }

        if (items is null)
        {
            return PreviewValidationResult<IReadOnlyList<PreviewActivityItem>>.Success(Array.Empty<PreviewActivityItem>());
        }

        var newestFirst = string.Equals(sortResult.Value, PreviewContractConstants.SortNewestFirst, StringComparison.Ordinal);

        var indexed = items.Select((item, index) => (item, index)).ToList();
        indexed.Sort((left, right) =>
        {
            var leftTs = left.item.FixtureTimestamp;
            var rightTs = right.item.FixtureTimestamp;

            if (leftTs is null && rightTs is null)
            {
                return left.index.CompareTo(right.index);
            }

            if (leftTs is null)
            {
                return 1;
            }

            if (rightTs is null)
            {
                return -1;
            }

            var cmp = newestFirst
                ? rightTs.Value.UtcDateTime.CompareTo(leftTs.Value.UtcDateTime)
                : leftTs.Value.UtcDateTime.CompareTo(rightTs.Value.UtcDateTime);

            return cmp != 0 ? cmp : left.index.CompareTo(right.index);
        });

        return PreviewValidationResult<IReadOnlyList<PreviewActivityItem>>.Success(
            indexed.Select(x => x.item).ToArray());
    }

    public static PreviewValidationResult<PreviewUpcomingDueQuery> ValidateUpcomingDueQuery(
        int? limit,
        string? referenceDate,
        string? scenario)
    {
        var limitResult = ValidateLimit(limit);
        if (!limitResult.IsValid)
        {
            return PreviewValidationResult<PreviewUpcomingDueQuery>.Failure(
                limitResult.Error!.Code,
                limitResult.Error.Message,
                limitResult.Error.Field);
        }

        var dateResult = ValidateReferenceDate(referenceDate);
        if (!dateResult.IsValid)
        {
            return PreviewValidationResult<PreviewUpcomingDueQuery>.Failure(
                dateResult.Error!.Code,
                dateResult.Error.Message,
                dateResult.Error.Field);
        }

        var scenarioResult = ValidateUpcomingDueScenario(scenario);
        if (!scenarioResult.IsValid)
        {
            return PreviewValidationResult<PreviewUpcomingDueQuery>.Failure(
                scenarioResult.Error!.Code,
                scenarioResult.Error.Message,
                scenarioResult.Error.Field);
        }

        return PreviewValidationResult<PreviewUpcomingDueQuery>.Success(
            new PreviewUpcomingDueQuery(limitResult.Value, dateResult.Value!, scenarioResult.Value!));
    }

    public static PreviewValidationResult<PreviewActivityQuery> ValidateActivityQuery(
        int? limit,
        int? offset,
        string? sortOrder,
        string? scenario)
    {
        var paginationResult = ValidatePagination(limit, offset);
        if (!paginationResult.IsValid)
        {
            return PreviewValidationResult<PreviewActivityQuery>.Failure(
                paginationResult.Error!.Code,
                paginationResult.Error.Message,
                paginationResult.Error.Field);
        }

        var sortResult = ValidateSortOrder(sortOrder);
        if (!sortResult.IsValid)
        {
            return PreviewValidationResult<PreviewActivityQuery>.Failure(
                sortResult.Error!.Code,
                sortResult.Error.Message,
                sortResult.Error.Field);
        }

        var scenarioResult = ValidateActivityScenario(scenario);
        if (!scenarioResult.IsValid)
        {
            return PreviewValidationResult<PreviewActivityQuery>.Failure(
                scenarioResult.Error!.Code,
                scenarioResult.Error.Message,
                scenarioResult.Error.Field);
        }

        return PreviewValidationResult<PreviewActivityQuery>.Success(
            new PreviewActivityQuery(
                paginationResult.Value!.Limit,
                paginationResult.Value.Offset,
                sortResult.Value!,
                scenarioResult.Value!));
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
