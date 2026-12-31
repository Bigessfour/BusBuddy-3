using System.Net;
using System.Text.RegularExpressions;
using BusBuddy.Core.Data;
using BusBuddy.Core.Models;
using BusBuddy.Core.MultiTenancy;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
    private const string SeededTenantSlug = "lamar-re2";

    [OneTimeSetUp]
    public void InstallPlaywrightBrowsers()
    {
        var exit = Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
        if (exit != 0)
        {
            Assert.Inconclusive("Playwright chromium install failed.");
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
        Environment.SetEnvironmentVariable("BOOTSTRAP_TENANT_SLUG", SeededTenantSlug);

        var dataProtectionDir = Path.Combine(Path.GetTempPath(), "busbuddy-auth-ci", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataProtectionDir);
        Environment.SetEnvironmentVariable("BUSBUDDY_DATA_PROTECTION_KEYS_PATH", dataProtectionDir);

        await using var factory = CreateFactory(connectionString, dataProtectionDir);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        await SignInAsync(client, email, password, $"/t/{SeededTenantSlug}/dashboard");

        foreach (var path in new[]
                 {
                     $"/t/{SeededTenantSlug}/dashboard",
                     $"/t/{SeededTenantSlug}/students",
                     $"/t/{SeededTenantSlug}/map",
                     $"/t/{SeededTenantSlug}/invites",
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
        Environment.SetEnvironmentVariable("BOOTSTRAP_TENANT_SLUG", SeededTenantSlug);

        var dataProtectionDir = Path.Combine(Path.GetTempPath(), "busbuddy-auth-ci", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataProtectionDir);
        Environment.SetEnvironmentVariable("BUSBUDDY_DATA_PROTECTION_KEYS_PATH", dataProtectionDir);

        var listenPort = Random.Shared.Next(5500, 64000);
        var baseAddress = $"http://127.0.0.1:{listenPort}";

        await using var factory = new KestrelWebApplicationFactory { ListenUrl = baseAddress }
            .WithWebHostBuilder(builder => ConfigureBuilder(builder, connectionString, dataProtectionDir));

        await WaitUntilReachableAsync(baseAddress);

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync($"{baseAddress}/account/signin");
        await page.FillAsync("input[name='email']", email);
        await page.FillAsync("input[name='password']", password);
        await page.ClickAsync("button[type='submit']");
        await page.WaitForURLAsync($"**/{SeededTenantSlug}/**");

        await page.GotoAsync($"{baseAddress}/t/{SeededTenantSlug}/students");
        var countLocator = page.Locator("[data-testid='student-row-count']");
        await countLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });

        await page.WaitForFunctionAsync(
            "() => { const el = document.querySelector('[data-testid=\"student-row-count\"]'); return el && el.textContent !== '0'; }",
            null,
            new PageWaitForFunctionOptions { Timeout = 30_000 });

        var countText = await countLocator.InnerTextAsync();
        int.Parse(countText).Should().BeGreaterThan(0, "interactive circuit should bind tenant and load seeded students");

        var gridRows = page.Locator(".e-gridcontent .e-row");
        await gridRows.First.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        (await gridRows.CountAsync()).Should().BeGreaterThan(0);
    }

    private static void ConfigureBuilder(IWebHostBuilder builder, string connectionString, string dataProtectionDir)
    {
        builder.UseSetting("ConnectionStrings:BusBuddy", connectionString);
        builder.UseSetting("BusBuddy:DataProtectionKeysPath", dataProtectionDir);
        builder.UseSetting("BusBuddy:UseHttpsRedirection", "false");
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString, string dataProtectionDir) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => ConfigureBuilder(builder, connectionString, dataProtectionDir));

    private static async Task SignInAsync(HttpClient client, string email, string password, string returnUrl)
    {
        var signInPage = await client.GetAsync("/account/signin");
        signInPage.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await signInPage.Content.ReadAsStringAsync();
        var (afName, afToken) = ExtractAntiforgery(html);

        var form = new Dictionary<string, string>
        {
            [afName] = afToken,
            ["email"] = email,
            ["password"] = password,
            ["returnUrl"] = returnUrl,
        };

        using var loginContent = new FormUrlEncodedContent(form);
        var loginResponse = await client.PostAsync("/account/signin", loginContent);
        if (loginResponse.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found)
        {
            return;
        }

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK, "auto-redirect client should land on return URL after sign-in");
        loginResponse.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/t/");
    }

    private static async Task WaitUntilReachableAsync(string baseAddress)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        for (var attempt = 0; attempt < 120; attempt++)
        {
            try
            {
                var response = await client.GetAsync($"{baseAddress}/account/signin");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(100);
        }

        throw new InvalidOperationException($"Kestrel host did not become reachable at {baseAddress}.");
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