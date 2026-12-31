using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BusBuddy.Web.Services;

public sealed class TenantAuthorizationService(
    Func<BusBuddyDbContext> adminDbFactory,
    AuthenticationStateProvider authenticationStateProvider)
{
    public async Task<TenantRole?> GetTenantRoleAsync(
        Guid tenantId,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        userId ??= (await authenticationStateProvider.GetAuthenticationStateAsync()).User
            .FindFirstValue(ClaimTypes.NameIdentifier);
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

    public async Task<bool> CanManageInvitesAsync(
        Guid tenantId,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var role = await GetTenantRoleAsync(tenantId, userId, cancellationToken);
        return role is TenantRole.DistrictAdmin or TenantRole.PlatformAdmin;
    }
}