using BusBuddy.Core.Data;
using BusBuddy.Core.Utilities;
using BusBuddy.Core.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BusBuddy.Web.Services;

/// <summary>Resolves <c>/t/{slug}/</c> and Blazor circuit traffic into <see cref="ScopedTenantContext"/>.</summary>
public sealed class TenantResolutionMiddleware(
    RequestDelegate next,
    BusBuddyConnectionString connectionString)
{
    private static bool IsBlazorCircuitPath(string path) =>
        path.StartsWith("/_blazor", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/_framework/blazor", StringComparison.OrdinalIgnoreCase);

    public async Task InvokeAsync(
        HttpContext http,
        ScopedTenantContext tenantContext,
        TenantBindingService bindingService)
    {
        var path = http.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/t/", StringComparison.OrdinalIgnoreCase))
        {
            await ResolveTenantRouteAsync(http, tenantContext, bindingService);
        }
        else if (IsBlazorCircuitPath(path))
        {
            var slug = TenantBindingService.ReadSlugCookie(http.Request)
                ?? TenantBindingService.ReadSlugFromReferer(http.Request);
            if (!string.IsNullOrWhiteSpace(slug))
            {
                http.Items[TenantResolutionHttpItems.SlugKey] = slug;
                var bound = await bindingService.TryBindAuthenticatedMemberAsync(slug, http.RequestAborted);
                http.Items[TenantResolutionHttpItems.StatusKey] = bound
                    ? TenantResolutionStatus.Resolved
                    : TenantResolutionStatus.Unavailable;
            }
        }

        await next(http);
    }

    private async Task ResolveTenantRouteAsync(
        HttpContext http,
        ScopedTenantContext tenantContext,
        TenantBindingService bindingService)
    {
        var path = http.Request.Path.Value ?? string.Empty;
        if (!TenantPathParser.TryGetSlugFromPath(path.AsSpan(), out var slug))
        {
            return;
        }

        http.Items[TenantResolutionHttpItems.SlugKey] = slug;

        try
        {
            if (http.User.Identity?.IsAuthenticated == true)
            {
                var bound = await bindingService.TryBindAuthenticatedMemberAsync(slug, http.RequestAborted);
                if (bound)
                {
                    bindingService.RememberSlugCookie(http, slug);
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.Resolved;
                }
                else
                {
                    http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.Unavailable;
                }

                return;
            }

            var optionsBuilder = new DbContextOptionsBuilder<BusBuddyDbContext>();
            optionsBuilder.UseBusBuddyPostgres(connectionString.Value);
            await using var db = new BusBuddyDbContext(optionsBuilder.Options, LegacyTenantContext.Instance);
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
            var tenant = await db.Tenants.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Slug == slug, http.RequestAborted);
            if (tenant is not null && string.Equals(tenant.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                tenantContext.SetTenant(tenant.Id);
                http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.Resolved;
            }
            else
            {
                http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.Unavailable;
            }
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.UndefinedColumn)
        {
            http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
        }
        catch (PostgresException)
        {
            http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
        }
        catch (NpgsqlException)
        {
            http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
        }
        catch (Exception)
        {
            http.Items[TenantResolutionHttpItems.StatusKey] = TenantResolutionStatus.DatabaseNotReady;
        }
    }
}