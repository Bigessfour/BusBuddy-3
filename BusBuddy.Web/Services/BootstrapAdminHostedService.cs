using Microsoft.AspNetCore.Identity;
using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;

namespace BusBuddy.Web.Services;

/// <summary>
/// One-time first admin when a tenant has no members and bootstrap env vars are set.
/// Remove env vars after the first successful boot.
/// </summary>
public sealed class BootstrapAdminHostedService(
    IServiceProvider services,
    ILogger<BootstrapAdminHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var email = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_EMAIL");
        var password = Environment.GetEnvironmentVariable("BOOTSTRAP_ADMIN_PASSWORD");
        var slug = Environment.GetEnvironmentVariable("BOOTSTRAP_TENANT_SLUG") ?? "lamar-re2";

        await using var scope = services.CreateAsyncScope();
        var adminDbFactory = scope.ServiceProvider.GetRequiredService<Func<BusBuddyDbContext>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var result = await BootstrapAdminSeeder.TrySeedAsync(
            adminDbFactory,
            userManager,
            email ?? string.Empty,
            password ?? string.Empty,
            slug,
            cancellationToken);

        switch (result)
        {
            case BootstrapAdminResult.Created:
                logger.LogInformation(
                    "Bootstrap district admin created for tenant {Slug}. Unset BOOTSTRAP_ADMIN_PASSWORD and rotate credentials.",
                    slug);
                break;
            case BootstrapAdminResult.SkippedTenantNotFound:
                logger.LogWarning("Bootstrap admin skipped: tenant slug {Slug} not found.", slug);
                break;
            case BootstrapAdminResult.SkippedTenantHasMembers:
                logger.LogInformation("Bootstrap admin skipped: tenant {Slug} already has members.", slug);
                break;
            case BootstrapAdminResult.SkippedUserExists:
                logger.LogWarning("Bootstrap admin skipped: bootstrap email already exists.");
                break;
            case BootstrapAdminResult.SkippedDatabaseNotReady:
                logger.LogInformation(
                    "Bootstrap admin skipped: database schema not ready (run migrations / efbundle first).");
                break;
            case BootstrapAdminResult.MembershipRepaired:
                logger.LogInformation(
                    "Bootstrap attached DistrictAdmin membership for existing user on tenant {Slug}.",
                    slug);
                break;
            case BootstrapAdminResult.FailedIdentityErrors:
                logger.LogError("Bootstrap admin failed: identity validation errors.");
                break;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}