using BusBuddy.Core.Data;
using BusBuddy.Core.Identity;
using BusBuddy.Core.MultiTenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BusBuddy.Web.Services;

public sealed class InviteService(
    Func<BusBuddyDbContext> adminDbFactory,
    UserManager<ApplicationUser> userManager)
{
    public async Task<UserInvite> CreateInviteAsync(
        string email,
        Guid tenantId,
        TenantRole role,
        string createdByUserId,
        CancellationToken cancellationToken = default)
    {
        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
        var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var invite = new UserInvite
        {
            Id = Guid.NewGuid(),
            Email = email.Trim(),
            TenantId = tenantId,
            Role = role,
            Token = token,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
            CreatedByUserId = createdByUserId,
        };
        db.UserInvites.Add(invite);
        await db.SaveChangesAsync(cancellationToken);
        return invite;
    }

    public async Task<(ApplicationUser User, TenantMembership Membership)?> AcceptInviteAsync(
        string token,
        string password,
        CancellationToken cancellationToken = default)
    {
        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
        var invite = await db.UserInvites.FirstOrDefaultAsync(i => i.Token == token, cancellationToken);
        if (invite is null || invite.AcceptedAt is not null || invite.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return null;
        }

        var user = new ApplicationUser
        {
            UserName = invite.Email,
            Email = invite.Email,
            EmailConfirmed = true,
            InviteAcceptedAt = DateTimeOffset.UtcNow,
        };
        var create = await userManager.CreateAsync(user, password);
        if (!create.Succeeded)
        {
            return null;
        }

        invite.AcceptedAt = DateTimeOffset.UtcNow;
        var membership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TenantId = invite.TenantId,
            Role = invite.Role,
        };
        db.TenantMemberships.Add(membership);
        await db.SaveChangesAsync(cancellationToken);
        return (user, membership);
    }

    public async Task<UserInvite?> FindValidInviteAsync(string token, CancellationToken cancellationToken = default)
    {
        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return await db.UserInvites.AsNoTracking()
            .FirstOrDefaultAsync(
                i => i.Token == token && i.AcceptedAt == null && i.ExpiresAt >= DateTimeOffset.UtcNow,
                cancellationToken);
    }

    public async Task<IReadOnlyList<UserInvite>> ListInvitesForTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return await db.UserInvites.AsNoTracking()
            .Where(i => i.TenantId == tenantId)
            .OrderByDescending(i => i.ExpiresAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RevokeInviteAsync(
        Guid inviteId,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
        var invite = await db.UserInvites.FirstOrDefaultAsync(
            i => i.Id == inviteId && i.TenantId == tenantId,
            cancellationToken);
        if (invite is null || invite.AcceptedAt is not null)
        {
            return false;
        }

        db.UserInvites.Remove(invite);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}