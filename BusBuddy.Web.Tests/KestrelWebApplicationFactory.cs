using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace BusBuddy.Web.Tests;

/// <summary>Real Kestrel listener so Playwright can connect over TCP (TestServer is in-memory only).</summary>
internal sealed class KestrelWebApplicationFactory : WebApplicationFactory<Program>
{
    public required string ListenUrl { get; init; }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureWebHost(webBuilder =>
        {
            webBuilder.UseSetting(WebHostDefaults.ServerUrlsKey, ListenUrl);
            webBuilder.UseKestrel();
        });

        var host = builder.Build();
        host.Start();
        return host;
    }
}