using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BusBuddy.Web.Services;

public sealed class TenantAuthorizationService(
    Func<BusBuddyDbContext> adminDbFactory,
    IHttpContextAccessor httpContextAccessor)
{
    public async Task<TenantRole?> GetTenantRoleAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        var membership = await db.TenantMemberships.AsNoTracking()
            .FirstOrDefaultAsync(m => m.UserId == userId && m.TenantId == tenantId, cancellationToken);
        return membership?.Role;
    }

    public async Task<bool> CanManageInvitesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var role = await GetTenantRoleAsync(tenantId, cancellationToken);
        return role is TenantRole.DistrictAdmin or TenantRole.PlatformAdmin;
    }
}