using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using BusBuddy.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BusBuddy.Web.Tests;

/// <summary>
/// Applies the EF migration chain on Postgres 16 (CI service container).
/// Guards against migrations that fail on real Npgsql column naming or data-operation model gaps.
/// </summary>
[Category("Integration")]
public sealed class PostgresMigrationsIntegrationTests
{
    private const string TripEventPriorPlanSnapshotMigration = "20261102120000_TripEventPriorPlanSnapshot";
    private const string BlazorTenancyMigration = "20261231001840_BlazorTenancyAndIdentity";

    private static string? ConnectionString =>
        Environment.GetEnvironmentVariable("BUSBUDDY_CONNECTION")
        ?? Environment.GetEnvironmentVariable("POSTGRES_MIGRATION_TEST_CONNECTION");

    [Test]
    public async Task Full_migration_chain_on_empty_postgres_then_tenant_routes_do_not_500()
    {
        var connectionString = RequirePostgresConnectionString();
        await using var db = await CreateFreshDatabaseAsync(connectionString);
        await db.Database.MigrateAsync();
        await AssertMigrationChainAndLamarTenantAsync(db);
        await AssertTenantWebSmokeAsync(connectionString);
    }

    [Test]
    public async Task Migrate_from_TripEventPriorPlanSnapshot_state_applies_DutyEvents_and_BlazorTenancy()
    {
        var connectionString = RequirePostgresConnectionString();
        await using var db = await CreateFreshDatabaseAsync(connectionString);
        await db.Database.MigrateAsync(TripEventPriorPlanSnapshotMigration);

        var mid = await db.Database.GetAppliedMigrationsAsync();
        mid.Should().Contain(TripEventPriorPlanSnapshotMigration);
        mid.Should().NotContain(BlazorTenancyMigration);

        await db.Database.MigrateAsync();
        await AssertMigrationChainAndLamarTenantAsync(db);
    }

    private static string RequirePostgresConnectionString()
    {
        var connectionString = ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Inconclusive("Set BUSBUDDY_CONNECTION or POSTGRES_MIGRATION_TEST_CONNECTION for Postgres integration tests.");
        }

        Environment.SetEnvironmentVariable("SYNCFUSION_BUS_BUDDY", "ci-placeholder-not-a-real-license");
        return connectionString;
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

    private static async Task AssertMigrationChainAndLamarTenantAsync(BusBuddyDbContext db)
    {
        var applied = await db.Database.GetAppliedMigrationsAsync();
        applied.Should().Contain("20261103120000_DutyEvents");
        applied.Should().Contain(BlazorTenancyMigration);

        var lamar = await db.Tenants.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Slug == "lamar-re2");
        lamar.Should().NotBeNull();
        lamar!.Id.Should().Be(TenantIds.LamarRe2);
    }

    private static async Task AssertTenantWebSmokeAsync(string connectionString)
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:BusBuddy", connectionString);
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

        var dashboard = await client.GetAsync("/t/lamar-re2/dashboard");
        dashboard.StatusCode.Should().Be(System.Net.HttpStatusCode.Redirect);
        RedirectPath(dashboard.Headers.Location!).Should().StartWith("/account/signin");

        var missing = await client.GetAsync("/t/unknown-district/dashboard");
        missing.StatusCode.Should().Be(System.Net.HttpStatusCode.Redirect);
        RedirectPath(missing.Headers.Location!).Should().StartWith("/tenant-not-found");

        var setupPage = await client.GetAsync("/tenant-setup-required");
        setupPage.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    private static string RedirectPath(Uri location) =>
        location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
}