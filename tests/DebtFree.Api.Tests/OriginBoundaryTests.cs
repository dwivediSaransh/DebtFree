using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DebtFree.Application;
using DebtFree.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OriginBoundaryTests : IDisposable
{
    private const string OverviewQuery = "{ overview { currency totalOutstandingPaise asOf source } }";

    private static readonly string[] ForbiddenCorsAndCookieHeaders =
    [
        "Access-Control-Allow-Origin",
        "Access-Control-Allow-Credentials",
        "Access-Control-Allow-Methods",
        "Access-Control-Allow-Headers",
        "Access-Control-Expose-Headers",
        "Access-Control-Max-Age",
        "Set-Cookie"
    ];

    private readonly List<WebApplicationFactory<Program>> _factories = new();

    private sealed class CountingOverviewService : IOverviewService
    {
        public int Invocations { get; private set; }

        public Overview GetOverview()
        {
            Invocations++;
            return new("INR", null, null, "unavailable");
        }
    }

    private WebApplicationFactory<Program> CreateFactory(out CountingOverviewService service)
    {
        var svc = new CountingOverviewService();
        service = svc;
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IOverviewService));
                    if (descriptor is not null) services.Remove(descriptor);
                    services.AddSingleton<IOverviewService>(svc);
                });
            });
        _factories.Add(factory);
        return factory;
    }

    private static void AttachForgedCrossOriginMetadata(HttpRequestMessage request, string origin)
    {
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("Referer", "https://attacker.example/steal");
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer forged-cross-origin-jwt-token");
        request.Headers.TryAddWithoutValidation("Cookie", "__Host-debtfree_session=forged-session-cookie; debtfree_csrf=forged-csrf-cookie");
        request.Headers.TryAddWithoutValidation("X-CSRF-Token", "forged-csrf-cookie");
        request.Headers.TryAddWithoutValidation("x-app-slug", "debt-free");
        request.Headers.TryAddWithoutValidation("x-client-platform", "web");
        request.Headers.TryAddWithoutValidation("x-device-id", "forged-device-001");
        request.Headers.TryAddWithoutValidation("x-device-name", "attacker-browser");
        request.Headers.TryAddWithoutValidation("x-app-version", "9.9.9");
        request.Headers.TryAddWithoutValidation("x-user-id", "forged-user-999");
        request.Headers.TryAddWithoutValidation("x-tenant-id", "forged-tenant-999");
        request.Headers.TryAddWithoutValidation("x-linked-account-id", "forged-linked-account-999");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "203.0.113.195");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Host", "attacker.example");
    }

    private static void AssertNoCorsOrCookieGrant(HttpResponseMessage response)
    {
        var presentHeaders = response.Headers
            .Select(h => h.Key)
            .Concat(response.Content.Headers.Select(h => h.Key))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var header in ForbiddenCorsAndCookieHeaders)
        {
            Assert.False(presentHeaders.Contains(header), $"Unexpected security-sensitive response header present: {header}");
        }
    }

    private static void AssertUnavailableOverviewPayload(string body)
    {
        Assert.DoesNotContain("forged-cross-origin-jwt-token", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-session-cookie", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-linked-account-999", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-user-999", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(body);
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        Assert.True(doc.RootElement.TryGetProperty("data", out var data));
        var overview = data.GetProperty("overview");
        Assert.Equal("INR", overview.GetProperty("currency").GetString());
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("totalOutstandingPaise").ValueKind);
        Assert.Equal(JsonValueKind.Null, overview.GetProperty("asOf").ValueKind);
        Assert.Equal("unavailable", overview.GetProperty("source").GetString());
    }

    [Theory]
    [InlineData("https://attacker.example")]
    [InlineData("http://evil.localhost:3000")]
    [InlineData("null")]
    public async Task Post_WithHostileOrNullOriginAndForgedCredentials_Returns200UnavailableWithoutCorsOrCookieGrant(string origin)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = JsonContent.Create(new { query = OverviewQuery })
        };
        AttachForgedCrossOriginMetadata(request, origin);

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNoCorsOrCookieGrant(response);
        AssertUnavailableOverviewPayload(body);
    }

    [Theory]
    [InlineData("https://attacker.example")]
    [InlineData("http://evil.localhost:3000")]
    [InlineData("null")]
    public async Task Get_WithHostileOrNullOriginAndForgedCredentials_Returns200UnavailableWithoutCorsOrCookieGrant(string origin)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var encoded = Uri.EscapeDataString(OverviewQuery);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/graphql?query={encoded}");
        AttachForgedCrossOriginMetadata(request, origin);

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNoCorsOrCookieGrant(response);
        AssertUnavailableOverviewPayload(body);
    }

    [Theory]
    [InlineData("https://attacker.example")]
    [InlineData("http://127.0.0.1:4200")]
    [InlineData("null")]
    public async Task Options_Preflight_WithHostileOrNullOrigin_Returns404WithoutExecutingServiceOrGrantingCors(string origin)
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/graphql");
        AttachForgedCrossOriginMetadata(request, origin);
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
        request.Headers.TryAddWithoutValidation(
            "Access-Control-Request-Headers",
            "authorization,content-type,x-app-slug,x-client-platform,x-csrf-token,x-linked-account-id");

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNoCorsOrCookieGrant(response);
        Assert.Equal(0, svc.Invocations);
        Assert.DoesNotContain("\"overview\"", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("forged-cross-origin-jwt-token", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task UnsupportedMethods_WithHostileOriginAndForgedCredentials_Return404WithoutExecutingServiceAndPreserveHealthyFollowup(string method)
    {
        var factory = CreateFactory(out var svc);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), "/graphql")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { query = OverviewQuery }),
                Encoding.UTF8,
                "application/json")
        };
        AttachForgedCrossOriginMetadata(request, "https://attacker.example");

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNoCorsOrCookieGrant(response);
        Assert.Equal(0, svc.Invocations);
        Assert.DoesNotContain("\"overview\"", body, StringComparison.OrdinalIgnoreCase);

        using var followup = await client.PostAsJsonAsync("/graphql", new { query = OverviewQuery });
        var followupBody = await followup.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, followup.StatusCode);
        AssertNoCorsOrCookieGrant(followup);
        AssertUnavailableOverviewPayload(followupBody);
        Assert.Equal(1, svc.Invocations);
    }

    public void Dispose()
    {
        foreach (var factory in _factories)
        {
            factory.Dispose();
        }
    }
}
