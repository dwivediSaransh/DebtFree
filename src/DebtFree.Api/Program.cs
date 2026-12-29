using DebtFree.Api;
using DebtFree.Application;
using DebtFree.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
LocalOnlyHost.Configure(builder);
builder.Services.AddSingleton<IOverviewService, SyntheticOverviewService>();
builder.Services.AddSingleton<IPreviewSourcesRead, SyntheticPreviewSourcesRead>();
builder.Services.AddSingleton<IPreviewUpcomingDueRead, SyntheticPreviewUpcomingDueRead>();
builder.Services.AddSingleton<IPreviewActivityRead, SyntheticPreviewActivityRead>();
builder.Services.AddSingleton<IPreviewPayoffSummaryRead, SyntheticPreviewPayoffSummaryRead>();
builder.Services.AddSingleton<IPreviewAccountCapabilitiesRead, SyntheticPreviewAccountCapabilitiesRead>();
builder.Services.AddSingleton<IPreviewConsentDisclosuresRead, SyntheticPreviewConsentDisclosuresRead>();
builder.Services.AddSingleton<IPreviewSupportedLocalesRead, SyntheticPreviewSupportedLocalesRead>();
builder.Services.AddSingleton<IPreviewSignedOutBoundaryRead, SyntheticPreviewSignedOutBoundaryRead>();
builder.Services.AddSingleton<IPreviewPaymentScheduleRead, SyntheticPreviewPaymentScheduleRead>();
builder.Services.AddSingleton<IPreviewPayoffStrategiesRead, SyntheticPreviewPayoffStrategiesRead>();
builder.Services.AddSingleton<IPreviewDtiReadinessRead, SyntheticPreviewDtiReadinessRead>();
builder.Services.AddSingleton<IPreviewEmergencyBufferRead, SyntheticPreviewEmergencyBufferRead>();
builder.Services
    .AddGraphQLServer(maxAllowedRequestSize: LocalOnlyHost.MaxRequestBodyBytes)
    .AddQueryType<Query>()
    .InitializeOnStartup();

var app = builder.Build();
app.MapGraphQL();
app.Run();

public partial class Program { }
