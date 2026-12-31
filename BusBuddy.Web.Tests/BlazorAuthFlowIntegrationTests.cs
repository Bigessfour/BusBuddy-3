using System.Net;
using System.Text.RegularExpressions;
using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace BusBuddy.Web.Tests;

/// <summary>
/// Cookie-based sign-in against Postgres (same stack as production auth endpoints).
/// </summary>
[Category("Integration")]
public sealed class BlazorAuthFlowIntegrationTests
{
    private static readonly Regex AntiforgeryRegex = new(
        "<input[^>]*name=\"(?<name>[^\"]+)\"[^>]*value=\"(?<value>[^\"]+)\"[^>]*/>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static string? ConnectionString =>
        Environment.GetEnvironmentVariable("BUSBUDDY_CONNECTION")
        ?? Environment.GetEnvironmentVariable("POSTGRES_MIGRATION_TEST_CONNECTION");

    [Test]
    public async Task Bootstrap_admin_sign_in_reaches_tenant_pages()
    {
        var connectionString = RequirePostgresConnectionString();
        await using var db = await CreateFreshDatabaseAsync(connectionString);
        await db.Database.MigrateAsync();

        var email = $"ci-admin-{Guid.NewGuid():N}@busbuddy.test";
        var password = $"Pw-{Guid.NewGuid():N}!aA1";
        Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", email);
        Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", password);
        Environment.SetEnvironmentVariable("BOOTSTRAP_TENANT_SLUG", "lamar-re2");

        var dataProtectionDir = Path.Combine(Path.GetTempPath(), "busbuddy-auth-ci", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataProtectionDir);
        Environment.SetEnvironmentVariable("BUSBUDDY_DATA_PROTECTION_KEYS_PATH", dataProtectionDir);

        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:BusBuddy", connectionString);
                builder.UseSetting("BusBuddy:DataProtectionKeysPath", dataProtectionDir);
            });

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        var signInPage = await client.GetAsync("/account/signin");
        signInPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await signInPage.Content.ReadAsStringAsync();
        var (afName, afToken) = ExtractAntiforgery(html);

        var form = new Dictionary<string, string>
        {
            [afName] = afToken,
            ["email"] = email,
            ["password"] = password,
            ["returnUrl"] = "/t/lamar-re2/dashboard",
        };

        using var loginContent = new FormUrlEncodedContent(form);
        var loginResponse = await client.PostAsync("/account/signin", loginContent);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        RedirectPath(loginResponse.Headers.Location!).Should().Be("/t/lamar-re2/dashboard");

        foreach (var path in new[]
                 {
                     "/t/lamar-re2/dashboard",
                     "/t/lamar-re2/students",
                     "/t/lamar-re2/map",
                     "/t/lamar-re2/invites",
                 })
        {
            var page = await client.GetAsync(path);
            if (page.StatusCode == HttpStatusCode.Redirect)
            {
                RedirectPath(page.Headers.Location!).Should().NotStartWith("/account/signin", "session cookie should be set after sign-in");
            }

            page.StatusCode.Should().Be(HttpStatusCode.OK, await DiagAsync(path, page));
        }
    }

    private static string RequirePostgresConnectionString()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            Assert.Inconclusive("Set BUSBUDDY_CONNECTION for Blazor auth integration tests.");
        }

        Environment.SetEnvironmentVariable("SYNCFUSION_BUS_BUDDY", "ci-placeholder-not-a-real-license");
        return ConnectionString;
    }

    private static async Task<BusBuddyDbContext> CreateFreshDatabaseAsync(string connectionString)
    {
        BusBuddyDbContext.SkipGlobalSeedData = true;
        var options = new DbContextOptionsBuilder<BusBuddyDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        var db = new BusBuddyDbContext(options, LegacyTenantContext.Instance);
        await db.Database.EnsureDeletedAsync();
        return db;
    }

    private static (string Name, string Token) ExtractAntiforgery(string html)
    {
        foreach (Match match in AntiforgeryRegex.Matches(html))
        {
            if (match.Groups["name"].Value.Contains("RequestVerificationToken", StringComparison.Ordinal))
            {
                return (match.Groups["name"].Value, match.Groups["value"].Value);
            }
        }

        throw new InvalidOperationException("Antiforgery field not found on sign-in page.");
    }

    private static string RedirectPath(Uri location) =>
        location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;

    private static async Task<string> DiagAsync(string path, HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var snippet = body.Length <= 400 ? body : body[..400];
        return $"GET {path} returned {(int)response.StatusCode}: {snippet}";
    }
}