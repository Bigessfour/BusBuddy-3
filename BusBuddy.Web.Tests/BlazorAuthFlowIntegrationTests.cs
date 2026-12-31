using System.Net;
using System.Text.RegularExpressions;
using BusBuddy.Core.Data;
using BusBuddy.Core.Models;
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
        await SeedCiStudentsAsync(db);

        var email = $"ci-admin-{Guid.NewGuid():N}@busbuddy.test";
        var password = $"Pw-{Guid.NewGuid():N}!aA1";
        Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL", email);
        Environment.SetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD", password);
        Environment.SetEnvironmentVariable("BOOTSTRAP_TENANT_SLUG", "lamar-re2");

        var dataProtectionDir = Path.Combine(Path.GetTempPath(), "busbuddy-auth-ci", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataProtectionDir);
        Environment.SetEnvironmentVariable("BUSBUDDY_DATA_PROTECTION_KEYS_PATH", dataProtectionDir);

        await using var factory = CreateFactory(connectionString, dataProtectionDir);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });

        await SignInAsync(client, email, password, "/t/lamar-re2/dashboard");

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
    public async Task Students_grid_keeps_tenant_rows_after_tenant_cookie_and_blazor_bind()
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

        await using var factory = CreateFactory(connectionString, dataProtectionDir);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true,
            HandleCookies = true,
        });

        await SignInAsync(client, email, password, "/t/lamar-re2/students");

        var studentsHtml = await (await client.GetAsync("/t/lamar-re2/students")).Content.ReadAsStringAsync();
        studentsHtml.Should().Contain("CI-1001", "prerender should list seeded students when tenant is resolved");

        var beforeBlazor = await client.GetAsync("/test/tenant-students-sample");
        beforeBlazor.StatusCode.Should().Be(HttpStatusCode.OK);
        (await beforeBlazor.Content.ReadAsStringAsync()).Should().Contain("CI-1001");

        using var blazorProbe = new HttpRequestMessage(HttpMethod.Get, "/_blazor/initializers");
        blazorProbe.Headers.Referrer = new Uri(client.BaseAddress!, "/t/lamar-re2/students");
        var blazorResponse = await client.SendAsync(blazorProbe);
        blazorResponse.StatusCode.Should().NotBe(HttpStatusCode.Redirect);

        var afterBlazor = await client.GetAsync("/test/tenant-students-sample");
        afterBlazor.StatusCode.Should().Be(HttpStatusCode.OK);
        var sampleJson = await afterBlazor.Content.ReadAsStringAsync();
        sampleJson.Should().Contain("CI-1001", "tenant cookie + binding should survive Blazor circuit HTTP");

        studentsHtml.Should().Contain("data-testid=\"student-row-count\"", "students page exposes row count for diagnostics");
        studentsHtml.Should().NotContain(">0 loaded<", "prerender should load more than zero seeded rows");
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString, string dataProtectionDir) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:BusBuddy", connectionString);
                builder.UseSetting("BusBuddy:DataProtectionKeysPath", dataProtectionDir);
                builder.UseSetting("BusBuddy:UseHttpsRedirection", "false");
                builder.UseSetting("BusBuddy:ExposeTestEndpoints", "true");
            });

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