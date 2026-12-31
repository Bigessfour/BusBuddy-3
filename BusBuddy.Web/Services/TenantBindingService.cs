using BusBuddy.Core.Data;
using BusBuddy.Core.MultiTenancy;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BusBuddy.Web.Services;

/// <summary>
/// Binds <see cref="ScopedTenantContext"/> for authenticated members (fail closed otherwise).
/// </summary>
public sealed class TenantBindingService(
    ScopedTenantContext tenantContext,
    Func<BusBuddyDbContext> adminDbFactory,
    IHttpContextAccessor httpContextAccessor,
    AuthenticationStateProvider authenticationStateProvider)
{
    public const string ActiveTenantSlugCookie = "busbuddy.tenant.slug";

    private readonly SemaphoreSlim _bindGate = new(1, 1);
    private int _bindEpoch;

    public async Task<bool> TryBindAuthenticatedMemberAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return false;
        }

        var epoch = Interlocked.Increment(ref _bindEpoch);
        await _bindGate.WaitAsync(cancellationToken);
        try
        {
            if (!IsCurrentBind(epoch))
            {
                return await IsCurrentlyBoundToSlugAsync(slug, cancellationToken);
            }

            if (tenantContext.TenantId is Guid boundId)
            {
                var boundSlug = await LookupSlugAsync(boundId, cancellationToken);
                if (string.Equals(boundSlug, slug, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (!IsCurrentBind(epoch))
                {
                    return await IsCurrentlyBoundToSlugAsync(slug, cancellationToken);
                }

                tenantContext.Clear();
            }

            var userId = await ResolveAuthenticatedUserIdAsync(cancellationToken);
            if (string.IsNullOrEmpty(userId))
            {
                return false;
            }

            if (!IsCurrentBind(epoch))
            {
                return await IsCurrentlyBoundToSlugAsync(slug, cancellationToken);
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

            if (!IsCurrentBind(epoch))
            {
                return await IsCurrentlyBoundToSlugAsync(slug, cancellationToken);
            }

            tenantContext.SetTenant(tenant.Id);
            return true;
        }
        finally
        {
            _bindGate.Release();
        }
    }

    private bool IsCurrentBind(int epoch) => epoch == Volatile.Read(ref _bindEpoch);

    private async Task<string?> LookupSlugAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await using var checkDb = adminDbFactory();
        checkDb.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return await checkDb.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => t.Slug)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<bool> IsCurrentlyBoundToSlugAsync(string slug, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not Guid boundId)
        {
            return false;
        }

        var boundSlug = await LookupSlugAsync(boundId, cancellationToken);
        return string.Equals(boundSlug, slug, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string?> ResolveAuthenticatedUserIdAsync(CancellationToken cancellationToken)
    {
        if (httpContextAccessor.HttpContext is null)
        {
            return await GetAuthenticatedUserIdFromStateAsync();
        }

        var httpUser = httpContextAccessor.HttpContext.User;
        if (httpUser.Identity?.IsAuthenticated == true)
        {
            var fromHttp = httpUser.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(fromHttp))
            {
                return fromHttp;
            }
        }

        return await GetAuthenticatedUserIdFromStateAsync();
    }

    private async Task<string?> GetAuthenticatedUserIdFromStateAsync()
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        if (state.User.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        return state.User.FindFirstValue(ClaimTypes.NameIdentifier);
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

    /// <summary>
    /// Slug for <c>/_blazor</c> negotiate: referer path (tab URL) first, then request path, cookie last as hint only.
    /// </summary>
    public static string? ResolveBlazorCircuitSlug(HttpRequest request)
    {
        var fromReferer = ReadSlugFromReferer(request);
        if (!string.IsNullOrWhiteSpace(fromReferer))
        {
            return fromReferer;
        }

        var path = request.Path.Value ?? string.Empty;
        if (TenantPathParser.TryGetSlugFromPath(path.AsSpan(), out var pathSlug))
        {
            return pathSlug;
        }

        return ReadSlugCookie(request);
    }
}