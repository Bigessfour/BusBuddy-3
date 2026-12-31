using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BusBuddy.Web.Services;

/// <summary>
/// Binds <see cref="ScopedTenantContext"/> for authenticated members (fail closed otherwise).
/// Used from HTTP middleware for Blazor circuits and from tenant layout for interactive pages.
/// </summary>
public sealed class TenantBindingService(
    ScopedTenantContext tenantContext,
    Func<BusBuddyDbContext> adminDbFactory,
    IHttpContextAccessor httpContextAccessor)
{
    public const string ActiveTenantSlugCookie = "busbuddy.tenant.slug";

    public bool TenantAlreadyBound => tenantContext.TenantId is not null;

    public async Task<bool> TryBindAuthenticatedMemberAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        if (tenantContext.TenantId is not null)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(slug))
        {
            return false;
        }

        var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        await using var db = adminDbFactory();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;

        var tenant = await db.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.Slug == slug && t.Status == "Active",
                cancellationToken);
        if (tenant is null)
        {
            return false;
        }

        var hasMembership = await db.TenantMemberships.AsNoTracking()
            .AnyAsync(m => m.TenantId == tenant.Id && m.UserId == userId, cancellationToken);
        if (!hasMembership)
        {
            return false;
        }

        tenantContext.SetTenant(tenant.Id);
        return true;
    }

    public void RememberSlugCookie(HttpContext http, string slug)
    {
        http.Response.Cookies.Append(
            ActiveTenantSlugCookie,
            slug,
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = http.Request.IsHttps,
                Path = "/",
                MaxAge = TimeSpan.FromHours(12),
            });
    }

    public static string? ReadSlugCookie(HttpRequest request)
    {
        if (request.Cookies.TryGetValue(ActiveTenantSlugCookie, out var slug)
            && !string.IsNullOrWhiteSpace(slug))
        {
            return slug;
        }

        return null;
    }

    public static string? ReadSlugFromReferer(HttpRequest request)
    {
        var referer = request.Headers.Referer.ToString();
        return TenantPathParser.TryGetSlugFromUri(referer, out var slug) ? slug : null;
    }
}