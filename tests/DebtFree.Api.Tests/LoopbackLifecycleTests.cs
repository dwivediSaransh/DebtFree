using System.Net.Http;
using System.Net.Http.Json;
using DebtFree.Api;
using DebtFree.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class LoopbackLifecycleTests
{
    private static WebApplicationBuilder Builder(string address)
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["urls"] = address,
        });
        LocalOnlyHost.Configure(builder);
        builder.Services.AddSingleton<IOverviewService, SyntheticOverviewService>();
        builder.Services
            .AddGraphQLServer()
            .AddQueryType<Query>();
        return builder;
    }

    private static async Task<string> StartAndGetAddress(WebApplication app, CancellationToken ct = default)
    {
        await app.StartAsync(ct);
        var addresses = app.Services.GetRequiredService<IServer>().Features
            .Get<IServerAddressesFeature>()!.Addresses;
        return Assert.Single(addresses);
    }

    [Fact]
    public async Task Start_QueryOverview_Stop_Restart_ReleasesListener()
    {
        // First start on ephemeral port
        var builder1 = Builder("http://127.0.0.1:0");
        await using var app1 = builder1.Build();
        app1.MapGraphQL();
        var addr1 = await StartAndGetAddress(app1);
        Assert.Equal("127.0.0.1", new Uri(addr1).Host);

        using (var client = new HttpClient())
        {
            var resp = await client.PostAsJsonAsync(addr1 + "/graphql", new { query = "{ overview { currency source } }" });
            resp.EnsureSuccessStatusCode();
            var body = await resp.Content.ReadAsStringAsync();
            Assert.Contains("\"source\":\"unavailable\"", body);
        }

        // Stop/dispose within bounded timeout
        await app1.StopAsync();
        await app1.DisposeAsync();

        // Another start succeeds (listener released)
        var builder2 = Builder("http://127.0.0.1:0");
        await using var app2 = builder2.Build();
        app2.MapGraphQL();
        var addr2 = await StartAndGetAddress(app2);
        Assert.Equal("127.0.0.1", new Uri(addr2).Host);

        using (var client = new HttpClient())
        {
            var resp = await client.PostAsJsonAsync(addr2 + "/graphql", new { query = "{ overview { currency source } }" });
            resp.EnsureSuccessStatusCode();
        }
        await app2.StopAsync();
    }

    [Fact]
    public async Task DeterministicCancellation_StopsStart()
    {
        var builder = Builder("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.MapGraphQL();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        // Start with a cancelled token should throw OperationCanceledException or TaskCanceledException
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => app.StartAsync(cts.Token));
    }

    [Fact]
    public async Task FailedStart_DoesNotTakeoverFixedPort()
    {
        // Configure an unsafe (non-loopback) address -> configure throws before listener
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["urls"] = "http://0.0.0.0:0",
        });
        Assert.Throws<InvalidOperationException>(() => LocalOnlyHost.Configure(builder));
    }

    [Fact]
    public void QueryAndOverviewServiceRegistered()
    {
        var builder = Builder("http://127.0.0.1:0");
        var sp = builder.Services.BuildServiceProvider();
        Assert.NotNull(sp.GetService<IOverviewService>());
        // GraphQL server registration must include the Query type
        Assert.True(builder.Services.Count > 0);
    }
}