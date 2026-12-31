using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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

        Tenant? tenant;
        bool hasMembers;
        try
        {
            await using var db = adminDbFactory();
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;

            tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Slug == tenantSlug, cancellationToken);
            if (tenant is null)
            {
                return BootstrapAdminResult.SkippedTenantNotFound;
            }

            hasMembers = await db.TenantMemberships.AnyAsync(m => m.TenantId == tenant.Id, cancellationToken);
        }
        catch (Exception ex) when (IsMissingSchema(ex))
        {
            return BootstrapAdminResult.SkippedDatabaseNotReady;
        }

        if (hasMembers)
        {
            return BootstrapAdminResult.SkippedTenantHasMembers;
        }

        var normalizedEmail = email.Trim();
        if (await userManager.FindByEmailAsync(normalizedEmail) is { } existingUser)
        {
            return await TryAttachMembershipAsync(adminDbFactory, existingUser, tenant, cancellationToken);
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

        try
        {
            await PersistDistrictAdminMembershipAsync(adminDbFactory, user.Id, tenant.Id, cancellationToken);
        }
        catch (Exception ex) when (!IsMissingSchema(ex))
        {
            await userManager.DeleteAsync(user);
            throw;
        }

        return BootstrapAdminResult.Created;
    }

    private static async Task<BootstrapAdminResult> TryAttachMembershipAsync(
        Func<BusBuddyDbContext> adminDbFactory,
        ApplicationUser existingUser,
        Tenant tenant,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var db = adminDbFactory();
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
            var hasMembership = await db.TenantMemberships.AnyAsync(
                m => m.TenantId == tenant.Id && m.UserId == existingUser.Id,
                cancellationToken);
            if (hasMembership)
            {
                return BootstrapAdminResult.SkippedUserExists;
            }

            await PersistDistrictAdminMembershipAsync(adminDbFactory, existingUser.Id, tenant.Id, cancellationToken);
            return BootstrapAdminResult.MembershipRepaired;
        }
        catch (Exception ex) when (IsMissingSchema(ex))
        {
            return BootstrapAdminResult.SkippedDatabaseNotReady;
        }
    }

    private static async Task PersistDistrictAdminMembershipAsync(
        Func<BusBuddyDbContext> adminDbFactory,
        string userId,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        await using var writeDb = adminDbFactory();
        writeDb.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
        writeDb.TenantMemberships.Add(new TenantMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TenantId = tenantId,
            Role = TenantRole.DistrictAdmin,
        });
        await writeDb.SaveChangesAsync(cancellationToken);
    }

    private static bool IsMissingSchema(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgres && postgres.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                return true;
            }

            if (current.Message.Contains("does not exist", StringComparison.OrdinalIgnoreCase)
                && current.Message.Contains("relation", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

public enum BootstrapAdminResult
{
    SkippedMissingConfiguration,
    SkippedTenantNotFound,
    SkippedTenantHasMembers,
    SkippedUserExists,
    SkippedDatabaseNotReady,
    FailedIdentityErrors,
    MembershipRepaired,
    Created,
}