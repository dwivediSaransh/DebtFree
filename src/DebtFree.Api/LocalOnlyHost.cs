using System.Net;

namespace DebtFree.Api;

/// <summary>The synthetic foundation has no deployment or external-listener approval.</summary>
public static class LocalOnlyHost
{
    /// <summary>
    /// Conservative 16 KiB request-body budget for the synthetic read-only overview endpoint.
    /// Bounds shallow wide or oversized JSON payloads below ASP.NET/Hot Chocolate multi-megabyte defaults;
    /// not a production capacity or sizing approval.
    /// </summary>
    public const int MaxRequestBodyBytes = 16 * 1024;

    public static void Configure(WebApplicationBuilder builder)
    {
        // Kestrel endpoints take precedence over URLs. Fail before starting any
        // listener rather than allowing configuration to widen this boundary.
        if (builder.Configuration.GetSection("Kestrel:Endpoints").GetChildren().Any())
            throw new InvalidOperationException("Configured Kestrel endpoints require a separately approved host.");

        var address = builder.Configuration["urls"] ?? "http://127.0.0.1:5089";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri)
            || uri.Scheme != "http" || !IPAddress.TryParse(uri.Host, out var ip)
            || !IPAddress.IsLoopback(ip) || uri.UserInfo.Length != 0
            || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0)
            throw new InvalidOperationException("A single numeric loopback HTTP listener is required.");

        builder.WebHost.UseUrls(address);
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = MaxRequestBodyBytes;
        });
    }
}
