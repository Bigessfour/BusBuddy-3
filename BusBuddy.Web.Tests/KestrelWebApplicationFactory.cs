using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace BusBuddy.Web.Tests;

/// <summary>Real Kestrel listener so Playwright can connect over TCP (TestServer is in-memory only).</summary>
internal sealed class KestrelWebApplicationFactory : WebApplicationFactory<Program>
{
    public required string ListenUrl { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(WebHostDefaults.ServerUrlsKey, ListenUrl);
        builder.UseKestrel();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = builder.Build();
        host.Start();
        return host;
    }
}