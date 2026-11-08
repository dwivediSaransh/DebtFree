using DebtFree.Api;
using DebtFree.Application;

var builder = WebApplication.CreateBuilder(args);
LocalOnlyHost.Configure(builder);
builder.Services.AddSingleton<IOverviewService, SyntheticOverviewService>();
builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>();

var app = builder.Build();
app.MapGraphQL();
app.Run();

public partial class Program { }
