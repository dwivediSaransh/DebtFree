namespace DebtFree.Infrastructure;

using System.Globalization;
using DebtFree.Application;
using DebtFree.Domain;

/// <summary>
/// Seed definition for constructing immutable synthetic source preview fixtures.
/// </summary>
public sealed record SyntheticPreviewSourceSeed(
    string Id,
    string Name,
    string Category,
    string Currency,
    string? OutstandingPaise,
    string? MinimumDuePaise,
    string? AsOfDate,
    string StatusText,
    string InterestRateLabel,
    string BoundaryNote,
    string Details,
    string? SourcePurpose,
    IReadOnlyList<string>? Limitations);

/// <summary>
/// Immutable in-memory repository serving bounded synthetic preview sources and provenance.
/// No database, live accounts, credentials, or external financial providers are accessed.
/// </summary>
public sealed class SyntheticPreviewSourcesRead : IPreviewSourcesRead
{
    private const string SampleCoverageNotice =
        "Sample fixture · Local preview model only · No real bank brands, credentials, or account linking";

    private const string EmptyCoverageNotice =
        "No sources have been added. Unknown balances are not treated as zero.";

    private static readonly string[] MonthNames =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    private static readonly IReadOnlyList<string> UnavailableLimitations =
    [
        "Missing provenance stays unavailable",
        "Unknown sources cannot be verified, estimated, or treated as zero",
        "No live bank verification or external account linking"
    ];

    private static readonly IReadOnlyList<SyntheticPreviewSourceSeed> DefaultSeeds =
    [
        new(
            Id: "fixture-housing-loan",
            Name: "Simulated Housing Loan (Fixture)",
            Category: "Housing Loan",
            Currency: PreviewContractConstants.DefaultCurrency,
            OutstandingPaise: "25000000",
            MinimumDuePaise: "2200000",
            AsOfDate: "2026-10-01",
            StatusText: "Simulated preview fixture · Requires update as of 2026-10-01",
            InterestRateLabel: "8.5% p.a.",
            BoundaryNote: "Local preview model only · No banking credentials connected · Fixture values are never advertised as verified real accounts",
            Details: "Fixed-rate synthetic preview fixture. No banking credentials connected. Not a verified real account.",
            SourcePurpose: "Secured amortizing housing loan preview for schedule and interest rate demonstration",
            Limitations:
            [
                "Synthetic local preview fixture only",
                "No live banking credentials or real-time ledger synchronization",
                "Not bank-verified: values are simulated and cannot be used for debt payoff advice",
                "Historical as-of date (2026-10-01): balance does not update from external institutions"
            ]),
        new(
            Id: "fixture-credit-card",
            Name: "Simulated Credit Card Balance (Fixture)",
            Category: "Unsecured Credit",
            Currency: PreviewContractConstants.DefaultCurrency,
            OutstandingPaise: "4500000",
            MinimumDuePaise: "250000",
            AsOfDate: "2026-10-15",
            StatusText: "Current preview fixture · Unverified synthetic fixture",
            InterestRateLabel: "42.0% APR",
            BoundaryNote: "Local memory-only preview fixture · Synthetic figures · Not a verified real account",
            Details: "Revolving balance preview fixture. Offline local test model only. Fixture values are never advertised as verified real accounts.",
            SourcePurpose: "Unsecured revolving credit line preview for high-APR balance and minimum due demonstration",
            Limitations:
            [
                "Synthetic local preview fixture only",
                "No live banking credentials or real-time ledger synchronization",
                "Not bank-verified: values are simulated and cannot be used for debt payoff advice",
                "Historical as-of date (2026-10-15): balance does not update from external institutions"
            ]),
        new(
            Id: "fixture-settled-loan",
            Name: "Simulated Paid-off Loan (Fixture)",
            Category: "Personal Loan",
            Currency: PreviewContractConstants.DefaultCurrency,
            OutstandingPaise: "0",
            MinimumDuePaise: "0",
            AsOfDate: "2026-10-20",
            StatusText: "Paid in full · Confirmed zero balance fixture",
            InterestRateLabel: "0.0% p.a.",
            BoundaryNote: "Local preview model only · Confirmed zero balance fixture · Not a verified real account",
            Details: "Fully paid synthetic preview personal loan fixture with confirmed ₹0.00 balance. Simulated fixture values are never advertised as verified real accounts.",
            SourcePurpose: "Settled personal loan preview for verified zero-balance display demonstration",
            Limitations:
            [
                "Synthetic local preview fixture only",
                "Zero balance is a simulated fixture state; not an official bank clearance or NOC",
                "Not bank-verified: values are simulated and cannot be used for debt payoff advice",
                "Historical as-of date (2026-10-20): balance does not update from external institutions"
            ]),
        new(
            Id: "fixture-large-bound",
            Name: "Simulated High-Value Facility (Large Bound)",
            Category: "Commercial Guarantee",
            Currency: PreviewContractConstants.DefaultCurrency,
            OutstandingPaise: "999999999999999999",
            MinimumDuePaise: "1000000000",
            AsOfDate: "2026-10-25",
            StatusText: "Simulated high-bound preview fixture · No lakh/crore shortcut",
            InterestRateLabel: "7.5% p.a.",
            BoundaryNote: "Local preview model only · No banking credentials connected · Fixture values are never advertised as verified real accounts",
            Details: "Maximum bounded synthetic preview fixture without precision loss or abbreviation shortcuts. Not a verified real account.",
            SourcePurpose: "High-value commercial guarantee preview for maximum precision and boundary demonstration",
            Limitations:
            [
                "Synthetic local preview fixture only",
                "Boundary test model; no institutional banking facility or line exists",
                "Not bank-verified: values are simulated and cannot be used for debt payoff advice",
                "Historical as-of date (2026-10-25): balance does not update from external institutions"
            ]),
        new(
            Id: "fixture-crore-bound",
            Name: "Simulated Commercial Credit (Crore Bound)",
            Category: "Commercial Facility",
            Currency: PreviewContractConstants.DefaultCurrency,
            OutstandingPaise: "1000000000",
            MinimumDuePaise: "10000000",
            AsOfDate: "2026-10-22",
            StatusText: "Simulated commercial preview fixture · Full ₹1,00,00,000.00 display",
            InterestRateLabel: "9.0% p.a.",
            BoundaryNote: "Local preview model only · Full INR format without abbreviation · Not a verified real account",
            Details: "Large multi-lakh/crore preview fixture ensuring standard en-IN grouping without abbreviation shortcuts. Not a verified real account.",
            SourcePurpose: "Commercial credit facility preview for multi-lakh and crore INR formatting demonstration",
            Limitations:
            [
                "Synthetic local preview fixture only",
                "Formatting boundary fixture; no commercial credit facility connected",
                "Not bank-verified: values are simulated and cannot be used for debt payoff advice",
                "Historical as-of date (2026-10-22): balance does not update from external institutions"
            ]),
        new(
            Id: "fixture-paise-only",
            Name: "Simulated Residual Fee (Paise Only)",
            Category: "Residual Fee",
            Currency: PreviewContractConstants.DefaultCurrency,
            OutstandingPaise: "50",
            MinimumDuePaise: "50",
            AsOfDate: "2026-10-28",
            StatusText: "Simulated fractional preview fixture · Confirmed exact paise",
            InterestRateLabel: "0.0% p.a.",
            BoundaryNote: "Local preview model only · Fractional paise precision preserved · Not a verified real account",
            Details: "Fractional synthetic preview fixture asserting sub-rupee paise formatting without truncation to zero. Not a verified real account.",
            SourcePurpose: "Residual fee preview for sub-rupee fractional paise precision demonstration",
            Limitations:
            [
                "Synthetic local preview fixture only",
                "Fractional paise test model; no fee collection or payment processor connected",
                "Not bank-verified: values are simulated and cannot be used for debt payoff advice",
                "Historical as-of date (2026-10-28): balance does not update from external institutions"
            ])
    ];

    private readonly IReadOnlyList<PreviewSourceDetail> _details;
    private readonly IReadOnlyDictionary<string, PreviewSourceDetail> _byId;

    public SyntheticPreviewSourcesRead()
        : this(DefaultSeeds)
    {
    }

    public static SyntheticPreviewSourcesRead CreateFromSeeds(IEnumerable<SyntheticPreviewSourceSeed> seeds) =>
        new(seeds);

    private SyntheticPreviewSourcesRead(IEnumerable<SyntheticPreviewSourceSeed> seeds)
    {
        ArgumentNullException.ThrowIfNull(seeds);

        var list = new List<PreviewSourceDetail>();
        var byId = new Dictionary<string, PreviewSourceDetail>(StringComparer.Ordinal);

        foreach (var seed in seeds)
        {
            var detail = BuildImmutableDetail(seed);
            if (!byId.TryAdd(detail.Item.Id, detail))
            {
                throw new ArgumentException($"Duplicate synthetic preview source id '{detail.Item.Id}'.", nameof(seeds));
            }
            list.Add(detail);
        }

        _details = Array.AsReadOnly(list.ToArray());
        _byId = byId;
    }

    public PreviewValidationResult<PreviewSourcePage> GetPreviewSources(int? limit = null, int? offset = null)
    {
        var pagination = PreviewQueryValidation.ValidatePagination(limit, offset);
        if (!pagination.IsValid)
        {
            return PreviewValidationResult<PreviewSourcePage>.Failure(
                pagination.Error!.Code,
                pagination.Error.Message,
                pagination.Error.Field);
        }

        var effectiveLimit = pagination.Value!.Limit;
        var effectiveOffset = pagination.Value.Offset;
        var totalCount = _details.Count;

        var items = effectiveOffset >= totalCount
            ? Array.Empty<PreviewSourceItem>()
            : _details.Skip(effectiveOffset).Take(effectiveLimit).Select(d => d.Item).ToArray();

        var hasMore = effectiveOffset + items.Length < totalCount;
        var displayStatus = totalCount == 0
            ? "Sample preview (0 sample fixtures)"
            : $"Sample preview ({totalCount} sample {(totalCount == 1 ? "fixture" : "fixtures")})";
        var coverageNotice = totalCount == 0 ? EmptyCoverageNotice : SampleCoverageNotice;

        return PreviewValidationResult<PreviewSourcePage>.Success(
            new PreviewSourcePage(
                Items: Array.AsReadOnly(items),
                TotalCount: totalCount,
                Limit: effectiveLimit,
                Offset: effectiveOffset,
                HasMore: hasMore,
                StatusSlug: "sample_preview",
                DisplayStatus: displayStatus,
                CoverageNotice: coverageNotice,
                CountInferred: false,
                IsSynthetic: true,
                IsReadOnlyPreview: true));
    }

    public PreviewValidationResult<PreviewSourceDetail?> GetPreviewSourceById(string id)
    {
        var idResult = PreviewQueryValidation.ValidateIdentifier(id, "id");
        if (!idResult.IsValid)
        {
            return PreviewValidationResult<PreviewSourceDetail?>.Failure(
                idResult.Error!.Code,
                idResult.Error.Message,
                idResult.Error.Field);
        }

        _byId.TryGetValue(idResult.Value!, out var detail);
        return PreviewValidationResult<PreviewSourceDetail?>.Success(detail);
    }

    private static PreviewSourceDetail BuildImmutableDetail(SyntheticPreviewSourceSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var idResult = PreviewQueryValidation.ValidateIdentifier(seed.Id, nameof(seed.Id));
        if (!idResult.IsValid)
        {
            throw new ArgumentException(idResult.Error!.Message, nameof(seed));
        }

        var currencyResult = PreviewQueryValidation.ValidateCurrency(seed.Currency, nameof(seed.Currency));
        if (!currencyResult.IsValid)
        {
            throw new ArgumentException(currencyResult.Error!.Message, nameof(seed));
        }

        var name = SanitizeNeutralText(seed.Name, "Simulated Source (Fixture)", nameof(seed.Name));
        var category = SanitizeNeutralText(seed.Category, "Preview Category", nameof(seed.Category));
        var statusText = SanitizeNeutralText(seed.StatusText, "Simulated preview fixture", nameof(seed.StatusText));
        var interestRateLabel = SanitizeNeutralText(seed.InterestRateLabel, "Not available", nameof(seed.InterestRateLabel));
        var boundaryNote = SanitizeNeutralText(seed.BoundaryNote, SampleCoverageNotice, nameof(seed.BoundaryNote));
        var detailsText = SanitizeNeutralText(seed.Details, "Synthetic local preview fixture only.", nameof(seed.Details));

        var outstandingPaise = PreviewQueryValidation.NormalizeOptionalPaiseOrNull(seed.OutstandingPaise);
        var minimumDuePaise = PreviewQueryValidation.NormalizeOptionalPaiseOrNull(seed.MinimumDuePaise);
        var asOfDate = PreviewQueryValidation.NormalizeCalendarDateOrNull(seed.AsOfDate);
        var parsedAsOfDate = PreviewQueryValidation.TryParseSafeCalendarDate(asOfDate);

        var hasCompleteProvenance =
            parsedAsOfDate is not null
            && outstandingPaise is not null
            && !string.IsNullOrWhiteSpace(seed.SourcePurpose);

        var provenanceStatus = hasCompleteProvenance
            ? PreviewContractConstants.ProvenanceStatusSyntheticPreview
            : PreviewContractConstants.ProvenanceStatusUnavailable;

        var sourcePurpose = hasCompleteProvenance
            ? SanitizeNeutralText(seed.SourcePurpose, "Not available", nameof(seed.SourcePurpose))
            : "Not available";

        var limitations = BuildLimitations(seed.Limitations, hasCompleteProvenance);

        DateTimeOffset? asOfTimestamp = parsedAsOfDate is null
            ? null
            : new DateTimeOffset(parsedAsOfDate.Value.Year, parsedAsOfDate.Value.Month, parsedAsOfDate.Value.Day, 0, 0, 0, TimeSpan.Zero);

        var amountOverview = outstandingPaise is null
            ? new Overview(currencyResult.Value!, null, asOfTimestamp, PreviewContractConstants.OverviewSourceUnavailable)
            : new Overview(currencyResult.Value!, outstandingPaise, asOfTimestamp, PreviewContractConstants.OverviewSourceManual);

        var overviewValidation = PreviewQueryValidation.ValidateOverview(amountOverview, previewOnly: true);
        if (!overviewValidation.IsValid)
        {
            throw new ArgumentException(overviewValidation.Error!.Message, nameof(seed));
        }

        var provenanceValidation = PreviewQueryValidation.ValidatePreviewProvenance(
            isSynthetic: true,
            isVerifiedSource: false,
            verificationStatus: PreviewContractConstants.VerificationStatusNotBankVerified,
            provenanceStatus: provenanceStatus,
            overviewSource: amountOverview.Source);
        if (!provenanceValidation.IsValid)
        {
            throw new ArgumentException(provenanceValidation.Error!.Message, nameof(seed));
        }

        var item = new PreviewSourceItem(
            Id: idResult.Value!,
            Name: name,
            Category: category,
            Currency: currencyResult.Value!,
            OutstandingPaise: outstandingPaise,
            MinimumDuePaise: minimumDuePaise,
            AsOfDate: asOfDate,
            StatusText: statusText,
            InterestRateLabel: interestRateLabel,
            BoundaryNote: boundaryNote,
            Details: detailsText,
            IsSample: true,
            SampleLabel: "Sample",
            SampleDisplayName: $"Sample · {name}",
            IsVerifiedSource: false,
            VerificationStatus: PreviewContractConstants.VerificationStatusNotBankVerified,
            ProvenanceStatus: provenanceStatus,
            IsSynthetic: true);

        var provenance = new PreviewSourceProvenance(
            FixtureId: idResult.Value!,
            SourcePurpose: sourcePurpose,
            AsOfDate: asOfDate,
            AsOfDisplay: FormatAsOfDisplay(parsedAsOfDate),
            Limitations: limitations,
            IsVerifiedSource: false,
            VerificationStatus: PreviewContractConstants.VerificationStatusNotBankVerified,
            ProvenanceStatus: provenanceStatus,
            AmountOverview: amountOverview);

        return new PreviewSourceDetail(
            Item: item,
            Provenance: provenance,
            IsSynthetic: true,
            IsReadOnlyPreview: true);
    }

    private static IReadOnlyList<string> BuildLimitations(
        IReadOnlyList<string>? rawLimitations,
        bool hasCompleteProvenance)
    {
        if (!hasCompleteProvenance || rawLimitations is null || rawLimitations.Count == 0)
        {
            return UnavailableLimitations;
        }

        var sanitized = new List<string>(rawLimitations.Count);
        foreach (var limitation in rawLimitations)
        {
            if (string.IsNullOrWhiteSpace(limitation))
            {
                continue;
            }
            sanitized.Add(SanitizeNeutralText(limitation, "Synthetic local preview fixture only", nameof(rawLimitations)));
        }

        return sanitized.Count == 0
            ? UnavailableLimitations
            : Array.AsReadOnly(sanitized.ToArray());
    }

    private static string SanitizeNeutralText(string? raw, string fallback, string fieldName)
    {
        var redacted = PreviewQueryValidation.RedactPrivateText(raw, fallback);
        var neutrality = PreviewQueryValidation.ValidateProviderNeutrality(redacted, fieldName);
        if (!neutrality.IsValid)
        {
            throw new ArgumentException(neutrality.Error!.Message, fieldName);
        }
        return neutrality.Value!;
    }

    private static string FormatAsOfDisplay(DateOnly? date) =>
        date is null
            ? "Not available"
            : string.Create(CultureInfo.InvariantCulture, $"{date.Value.Day:00} {MonthNames[date.Value.Month - 1]} {date.Value.Year:0000}");
}
