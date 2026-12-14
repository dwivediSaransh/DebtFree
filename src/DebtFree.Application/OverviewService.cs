namespace DebtFree.Application;

using DebtFree.Domain;

public interface IOverviewService
{
    Overview GetOverview();
}

public sealed class SyntheticOverviewService : IOverviewService
{
    public Overview GetOverview() => new("INR", null, null, "unavailable");
}
