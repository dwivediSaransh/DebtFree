namespace DebtFree.Domain;

public sealed record Overview(string Currency, string? TotalOutstandingPaise, DateTimeOffset? AsOf, string Source);
