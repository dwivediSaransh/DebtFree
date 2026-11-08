namespace DebtFree.Api;

using DebtFree.Application;
using DebtFree.Domain;
using HotChocolate;

public class Query
{
    public Overview Overview([Service] IOverviewService service) => service.GetOverview();
}
