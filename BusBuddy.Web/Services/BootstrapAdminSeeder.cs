using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BusBuddy.Web.Services;

public static class BootstrapAdminSeeder
{
    public static async Task<BootstrapAdminResult> TrySeedAsync(
        Func<BusBuddyDbContext> adminDbFactory,
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string tenantSlug,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return BootstrapAdminResult.SkippedMissingConfiguration;
        }

        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Slug == tenantSlug, cancellationToken);
        if (tenant is null)
        {
            return BootstrapAdminResult.SkippedTenantNotFound;
        }

        var hasMembers = await db.TenantMemberships.AnyAsync(m => m.TenantId == tenant.Id, cancellationToken);
        if (hasMembers)
        {
            return BootstrapAdminResult.SkippedTenantHasMembers;
        }

        var normalizedEmail = email.Trim();
        if (await userManager.FindByEmailAsync(normalizedEmail) is not null)
        {
            return BootstrapAdminResult.SkippedUserExists;
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
            InviteAcceptedAt = DateTimeOffset.UtcNow,
        };
        var create = await userManager.CreateAsync(user, password);
        if (!create.Succeeded)
        {
            return BootstrapAdminResult.FailedIdentityErrors;
        }

        await using var writeDb = adminDbFactory();
        writeDb.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
        writeDb.TenantMemberships.Add(new TenantMembership
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TenantId = tenant.Id,
            Role = TenantRole.DistrictAdmin,
        });
        await writeDb.SaveChangesAsync(cancellationToken);

        return BootstrapAdminResult.Created;
    }
}

public enum BootstrapAdminResult
{
    SkippedMissingConfiguration,
    SkippedTenantNotFound,
    SkippedTenantHasMembers,
    SkippedUserExists,
    FailedIdentityErrors,
    Created,
}