using System.Net;
using System.Text.RegularExpressions;
using BusBuddy.Core.Data;
using BusBuddy.Core.Models;
using BusBuddy.Core.MultiTenancy;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using NUnit.Framework;

namespace BusBuddy.Web.Tests;

/// <summary>
/// Cookie-based sign-in against Postgres (same stack as production auth endpoints).
/// </summary>
[Category("Integration")]
public sealed class BlazorAuthFlowIntegrationTests
{
    [OneTimeSetUp]
    public void InstallPlaywrightBrowsers()
    {
        var exit = Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
        if (exit != 0)
        {
            Assert.Inconclusive("Playwright chromium install failed; skip interactive grid assertion.");
        }
    }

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
        await SeedCiStudentsAsync(db);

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

    [Test]
    public async Task Students_grid_shows_rows_after_interactive_circuit_loads()
    {
        var connectionString = RequirePostgresConnectionString();
        await using var db = await CreateFreshDatabaseAsync(connectionString);
        await db.Database.MigrateAsync();
        await SeedCiStudentsAsync(db);

        var email = $"ci-grid-{Guid.NewGuid():N}@busbuddy.test";
        var password = $"Pw-{Guid.NewGuid():N}!aA1";
        Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", email);
        Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", password);
        Environment.SetEnvironmentVariable("BOOTSTRAP_TENANT_SLUG", "lamar-re2");

        var dataProtectionDir = Path.Combine(Path.GetTempPath(), "busbuddy-auth-ci", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataProtectionDir);
        Environment.SetEnvironmentVariable("BUSBUDDY_DATA_PROTECTION_KEYS_PATH", dataProtectionDir);

        var listenPort = Random.Shared.Next(5500, 64000);
        var baseAddress = $"http://127.0.0.1:{listenPort}";

        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:BusBuddy", connectionString);
                builder.UseSetting("BusBuddy:DataProtectionKeysPath", dataProtectionDir);
                builder.UseSetting("BusBuddy:UseHttpsRedirection", "false");
                builder.UseUrls(baseAddress);
                builder.ConfigureKestrel(options => options.ListenLocalhost(listenPort));
            });

        _ = factory.CreateClient();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync($"{baseAddress}/account/signin");
        await page.FillAsync("input[name='email']", email);
        await page.FillAsync("input[name='password']", password);
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync("**/t/lamar-re2/dashboard**");

        await page.GotoAsync($"{baseAddress}/t/lamar-re2/students");
        var countLocator = page.Locator("[data-testid='student-row-count']");
        await countLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 20_000 });
        var countText = await countLocator.InnerTextAsync();
        int.Parse(countText).Should().BeGreaterThan(0, "interactive circuit should keep tenant scope and load rows");

        var gridRows = page.Locator(".e-gridcontent .e-row");
        await gridRows.First.WaitForAsync(new LocatorWaitForOptions { Timeout = 20_000 });
        (await gridRows.CountAsync()).Should().BeGreaterThan(0);
    }

    private static async Task SeedCiStudentsAsync(BusBuddyDbContext db)
    {
        if (await db.Students.AnyAsync(s => s.TenantId == TenantIds.LamarRe2))
        {
            return;
        }

        db.Students.AddRange(
            new Student
            {
                TenantId = TenantIds.LamarRe2,
                StudentName = "CI Student A",
                StudentNumber = "CI-1001",
                Grade = "5",
                School = "Test Elementary",
            },
            new Student
            {
                TenantId = TenantIds.LamarRe2,
                StudentName = "CI Student B",
                StudentNumber = "CI-1002",
                Grade = "6",
                School = "Test Elementary",
            });

        await db.SaveChangesAsync();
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