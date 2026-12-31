using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace BusBuddy.Web.Tests;

/// <summary>
/// Hosts the app on a real Kestrel URL so Playwright can open TCP connections (TestServer alone cannot).
/// </summary>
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