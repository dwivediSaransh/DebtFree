using System.Net.Http;
using DebtFree.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class LocalOnlyHostTests
{
    private static WebApplicationBuilder Builder(string address)
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        // Tests never inherit a developer's endpoint or credential configuration.
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["urls"] = address,
            ["SyntheticMarker"] = "retained"
        });
        return builder;
    }

    [Theory]
    [InlineData("http://0.0.0.0:0")]
    [InlineData("http://[::]:0")]
    [InlineData("http://*:5089")]
    [InlineData("http://localhost:5089")]
    [InlineData("https://127.0.0.1:5089")]
    [InlineData("http://127.0.0.1:5089;http://127.0.0.2:5090")]
    [InlineData("http://127.0.0.1:5089/?token=private")]
    [InlineData("http://user:private@127.0.0.1:5089")]
    [InlineData("http://127.0.0.1:5089/path")]
    [InlineData("http://127.0.0.1:5089/#private")]
    public void UnsafeAddressesFailBeforeAnyListenerStarts(string address)
    {
        var error = Assert.Throws<InvalidOperationException>(() => LocalOnlyHost.Configure(Builder(address)));
        Assert.DoesNotContain("private", error.Message);
    }

    [Fact]
    public void KestrelEndpointOverridesAreRejectedWithoutStartingThem()
    {
        var builder = Builder("http://127.0.0.1:0");
        builder.Configuration["Kestrel:Endpoints:Alternate:Url"] = "http://127.0.0.2:0";
        Assert.Throws<InvalidOperationException>(() => LocalOnlyHost.Configure(builder));
    }

    [Fact]
    public async Task AcceptedListenerServesRealHttpAndRetainsUnrelatedConfiguration()
    {
        var builder = Builder("http://127.0.0.1:0");
        LocalOnlyHost.Configure(builder);
        Assert.Equal("retained", builder.Configuration["SyntheticMarker"]);
        await using var app = builder.Build();
        app.MapGet("/synthetic-check", () => "local-only");
        await app.StartAsync();
        try
        {
            var addresses = app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()!.Addresses;
            var address = Assert.Single(addresses);
            Assert.Equal("127.0.0.1", new Uri(address).Host);
            using var client = new HttpClient();
            Assert.Equal("local-only", await client.GetStringAsync(address + "/synthetic-check"));
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task DefaultListenerIsNumericLoopback()
    {
        var builder = Builder("http://127.0.0.1:0");
        builder.Configuration["urls"] = null;
        LocalOnlyHost.Configure(builder);
        await using var app = builder.Build();
        // The server address collection is populated only after StartAsync;
        // inspect host configuration without opening a fixed test port.
        Assert.Equal("http://127.0.0.1:5089", builder.WebHost.GetSetting("urls"));
    }
}
