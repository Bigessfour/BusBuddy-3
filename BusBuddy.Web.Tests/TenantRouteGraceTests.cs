using System.Net;
using BusBuddy.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BusBuddy.Web.Tests;

public sealed class TenantRouteGraceTests
{
    [Test]
    public async Task Unreachable_postgres_redirects_tenant_route_to_setup_not_500()
    {
        Environment.SetEnvironmentVariable("SYNCFUSION_BUS_BUDDY", "ci-placeholder-not-a-real-license");

        var conn = $"Host=127.0.0.1;Port=1;Database={Guid.NewGuid():N};Username=nobody;Password=nobody";

        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:BusBuddy", conn);
                builder.ConfigureServices(services =>
                {
                    foreach (var d in services.Where(d => d.ServiceType == typeof(IHostedService)
                                                          && d.ImplementationType == typeof(BootstrapAdminHostedService)).ToList())
                    {
                        services.Remove(d);
                    }
                });
            });

        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync("/t/lamar-re2/dashboard");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().StartWith("/tenant-setup-required");
    }
}